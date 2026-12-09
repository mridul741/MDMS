extern alias WorkerAsm;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MDMS.Application.Interfaces;
using MDMS.Application.Settings;
using MDMS.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MDMS.API.Tests;

public sealed class SecurityAndRulesTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public SecurityAndRulesTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Unauthenticated_Request_Returns_401()
    {
        var response = await _client.GetAsync("/api/dashboard/end-user");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Malformed_Jwt_Returns_401()
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "/api/dashboard/end-user");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "invalid.jwt.token");
        var response = await _client.SendAsync(req);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Deactivated_User_Login_Returns_403()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "customer24@mdms.local",
            password = "Mdms@1234"
        });
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Customer_Cannot_Access_Zones_Or_Another_Customers_Bill()
    {
        var token = await LoginAsync("customer01@mdms.local", "Mdms@1234");

        var zonesRes = await SendWithTokenAsync(HttpMethod.Get, "/api/zones", token);
        Assert.Equal(HttpStatusCode.Forbidden, zonesRes.StatusCode);

        var otherBillRes = await SendWithTokenAsync(HttpMethod.Get, "/api/bills/13", token);
        Assert.Equal(HttpStatusCode.Forbidden, otherBillRes.StatusCode);

        var otherBillPdfRes = await SendWithTokenAsync(HttpMethod.Get, "/api/bills/13/pdf", token);
        Assert.Equal(HttpStatusCode.Forbidden, otherBillPdfRes.StatusCode);
    }

    [Fact]
    public async Task ZoneAdmin_Cannot_Access_Another_Zone_Or_Enterprise_Endpoints()
    {
        var token = await LoginAsync("zone.north@mdms.local", "Mdms@1234");

        var ownZoneRes = await SendWithTokenAsync(HttpMethod.Get, "/api/dashboard/zone", token);
        Assert.Equal(HttpStatusCode.OK, ownZoneRes.StatusCode);

        var otherZoneRes = await SendWithTokenAsync(HttpMethod.Get, "/api/dashboard/zone?zoneId=2", token);
        Assert.Equal(HttpStatusCode.Forbidden, otherZoneRes.StatusCode);

        var entZonesRes = await SendWithTokenAsync(HttpMethod.Get, "/api/zones", token);
        Assert.Equal(HttpStatusCode.Forbidden, entZonesRes.StatusCode);
    }

    [Fact]
    public async Task EnterpriseAdmin_Cannot_Create_Customer()
    {
        var token = await LoginAsync("enterprise.admin@mdms.local", "Mdms@1234");
        var res = await SendJsonWithTokenAsync(HttpMethod.Post, "/api/customers", token, new
        {
            name = "Blocked Customer",
            email = "blocked.test@mdms.local",
            phone = "+91-90000-99999"
        });

        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task ZoneAdmin_Cannot_Create_Meter_In_Another_Zone()
    {
        var token = await LoginAsync("zone.north@mdms.local", "Mdms@1234");
        var res = await SendJsonWithTokenAsync(HttpMethod.Post, "/api/meters", token, new
        {
            meterNumber = "MTR-TEST-CROSS",
            ownerId = 6,
            zoneId = 2,
            address = "Cross Zone St",
            tariffCategory = "Residential-A"
        });

        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task ZoneMap_Returns_Scoped_Markers_For_Enterprise_And_ZoneAdmin()
    {
        var entToken = await LoginAsync("enterprise.admin@mdms.local", "Mdms@1234");
        var entRes = await SendWithTokenAsync(HttpMethod.Get, "/api/zones/map", entToken);
        Assert.Equal(HttpStatusCode.OK, entRes.StatusCode);
        var entMarkers = await entRes.Content.ReadFromJsonAsync<JsonElement[]>(JsonOptions);
        Assert.NotNull(entMarkers);
        Assert.True(entMarkers.Length >= 4);

        var zoneToken = await LoginAsync("zone.north@mdms.local", "Mdms@1234");
        var zoneRes = await SendWithTokenAsync(HttpMethod.Get, "/api/zones/map", zoneToken);
        Assert.Equal(HttpStatusCode.OK, zoneRes.StatusCode);
        var zoneMarkers = await zoneRes.Content.ReadFromJsonAsync<JsonElement[]>(JsonOptions);
        Assert.NotNull(zoneMarkers);
        Assert.Single(zoneMarkers);
    }

    [Fact]
    public async Task Notifications_Feed_Returns_UnreadCount_And_Items()
    {
        var token = await LoginAsync("customer01@mdms.local", "Mdms@1234");
        var res = await SendWithTokenAsync(HttpMethod.Get, "/api/notifications", token);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        var json = await res.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.True(json.TryGetProperty("unreadCount", out _));
        Assert.True(json.TryGetProperty("items", out var items));
        Assert.True(items.GetArrayLength() >= 1);
    }

    [Fact]
    public async Task BulkMeterCommands_ZoneAdmin_Can_Create_And_Query_Own_Zone_Meters()
    {
        var zoneToken = await LoginAsync("zone.north@mdms.local", "Mdms@1234");
        var metersRes = await SendWithTokenAsync(HttpMethod.Get, "/api/meters?scope=zone&pageSize=2", zoneToken);
        metersRes.EnsureSuccessStatusCode();
        var metersJson = await metersRes.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var meterIds = metersJson.GetProperty("meters").GetProperty("items")
            .EnumerateArray()
            .Select(m => m.GetProperty("id").GetInt32())
            .ToList();
        Assert.True(meterIds.Count >= 1);

        var createRes = await SendJsonWithTokenAsync(
            HttpMethod.Post,
            "/api/meter-commands/bulk",
            zoneToken,
            new { meterIds, commandType = "PingMeter" });

        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var summary = await createRes.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var requestId = summary.GetProperty("requestId").GetInt32();
        Assert.Equal(meterIds.Count, summary.GetProperty("totalCommands").GetInt32());

        var getSummary = await SendWithTokenAsync(HttpMethod.Get, $"/api/meter-commands/{requestId}", zoneToken);
        Assert.Equal(HttpStatusCode.OK, getSummary.StatusCode);

        var getItems = await SendWithTokenAsync(HttpMethod.Get, $"/api/meter-commands/{requestId}/commands", zoneToken);
        Assert.Equal(HttpStatusCode.OK, getItems.StatusCode);
        var items = await getItems.Content.ReadFromJsonAsync<JsonElement[]>(JsonOptions);
        Assert.NotNull(items);
        Assert.Equal(meterIds.Count, items.Length);
    }

    [Fact]
    public async Task BulkMeterCommands_ZoneAdmin_Cannot_Target_Other_Zone_And_Customer_Is_Forbidden()
    {
        var entToken = await LoginAsync("enterprise.admin@mdms.local", "Mdms@1234");
        var southMetersRes = await SendWithTokenAsync(HttpMethod.Get, "/api/meters?zoneId=2&pageSize=1", entToken);
        southMetersRes.EnsureSuccessStatusCode();
        var southJson = await southMetersRes.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var southMeterId = southJson.GetProperty("meters").GetProperty("items")[0].GetProperty("id").GetInt32();

        var northToken = await LoginAsync("zone.north@mdms.local", "Mdms@1234");
        var crossZoneRes = await SendJsonWithTokenAsync(
            HttpMethod.Post,
            "/api/meter-commands/bulk",
            northToken,
            new { meterIds = new[] { southMeterId }, commandType = "RequestLatestReading" });
        Assert.Equal(HttpStatusCode.Forbidden, crossZoneRes.StatusCode);

        var custToken = await LoginAsync("customer01@mdms.local", "Mdms@1234");
        var custRes = await SendJsonWithTokenAsync(
            HttpMethod.Post,
            "/api/meter-commands/bulk",
            custToken,
            new { meterIds = new[] { southMeterId }, commandType = "PingMeter" });
        Assert.Equal(HttpStatusCode.Forbidden, custRes.StatusCode);
    }

    [Fact]
    public async Task MeterCommandProcessor_Executes_And_Is_Idempotent()
    {
        var zoneToken = await LoginAsync("zone.north@mdms.local", "Mdms@1234");
        var metersRes = await SendWithTokenAsync(HttpMethod.Get, "/api/meters?scope=zone&pageSize=1", zoneToken);
        metersRes.EnsureSuccessStatusCode();
        var metersJson = await metersRes.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var meterId = metersJson.GetProperty("meters").GetProperty("items")[0].GetProperty("id").GetInt32();

        var createRes = await SendJsonWithTokenAsync(
            HttpMethod.Post,
            "/api/meter-commands/bulk",
            zoneToken,
            new { meterIds = new[] { meterId }, commandType = "RequestLatestReading" });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var summary = await createRes.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var requestId = summary.GetProperty("requestId").GetInt32();

        var itemsRes = await SendWithTokenAsync(HttpMethod.Get, $"/api/meter-commands/{requestId}/commands", zoneToken);
        itemsRes.EnsureSuccessStatusCode();
        var items = await itemsRes.Content.ReadFromJsonAsync<JsonElement[]>(JsonOptions);
        var commandId = items![0].GetProperty("id").GetInt32();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MdmsDbContext>();
            var processor = new WorkerAsm::MDMS.Worker.MeterCommandProcessor(
                db,
                Options.Create(new RabbitMqSettings()),
                NullLogger<WorkerAsm::MDMS.Worker.MeterCommandProcessor>.Instance);

            var msg = new MeterCommandMessage(commandId, requestId, meterId, "RequestLatestReading");
            Assert.True(await processor.ProcessAsync(msg));
            Assert.True(await processor.ProcessAsync(msg)); // Duplicate delivery must be idempotent
        }

        var updatedItemsRes = await SendWithTokenAsync(HttpMethod.Get, $"/api/meter-commands/{requestId}/commands", zoneToken);
        var updatedItems = await updatedItemsRes.Content.ReadFromJsonAsync<JsonElement[]>(JsonOptions);
        Assert.Equal("Succeeded", updatedItems![0].GetProperty("status").GetString());
        Assert.Equal(1, updatedItems[0].GetProperty("attemptCount").GetInt32());
        Assert.True(updatedItems[0].TryGetProperty("readingValue", out var readingProp) && readingProp.ValueKind == JsonValueKind.Number);
    }

    [Fact]
    public async Task FixedTariffBilling_CalculatesConsumption_And_BlocksDuplicatePeriodWith409()
    {
        var adminToken = await LoginAsync("zone.north@mdms.local", "Mdms@1234");
        var testMonth = new DateTime(2099, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MdmsDbContext>();
            var existingBills = db.Bills
                .Where(b => b.MeterId == 1 && b.BillingMonth == testMonth)
                .ToList();
            if (existingBills.Count > 0)
            {
                db.Bills.RemoveRange(existingBills);
            }

            var existingReadings = db.MeterReadings
                .Where(r => r.MeterId == 1 && r.ReadingTimestamp >= testMonth && r.ReadingTimestamp < testMonth.AddMonths(1))
                .ToList();
            if (existingReadings.Count > 0)
            {
                db.MeterReadings.RemoveRange(existingReadings);
            }

            db.MeterReadings.AddRange(
                new MDMS.Domain.Entities.MeterReading
                {
                    MeterId = 1,
                    ReadingValue = 1000.00m,
                    ReadingTimestamp = testMonth.AddDays(1),
                    Source = "Test",
                    Notes = "Opening"
                },
                new MDMS.Domain.Entities.MeterReading
                {
                    MeterId = 1,
                    ReadingValue = 1125.50m,
                    ReadingTimestamp = testMonth.AddDays(20),
                    Source = "Test",
                    Notes = "Closing"
                });
            await db.SaveChangesAsync();
        }

        var createRes = await SendJsonWithTokenAsync(
            HttpMethod.Post,
            "/api/billing/generate",
            adminToken,
            new { meterId = 1, billingMonth = testMonth });

        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var created = await createRes.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var consumption = created.GetProperty("consumptionKwh").GetDecimal();
        var tariff = created.GetProperty("tariffPerKwh").GetDecimal();
        var total = created.GetProperty("totalAmount").GetDecimal();

        Assert.Equal(125.50m, consumption);
        Assert.Equal(Math.Round(125.50m * tariff, 2), total);

        var dupRes = await SendJsonWithTokenAsync(
            HttpMethod.Post,
            "/api/billing/generate",
            adminToken,
            new { meterId = 1, billingMonth = testMonth });

        Assert.Equal(HttpStatusCode.Conflict, dupRes.StatusCode);

        var billsRes = await SendWithTokenAsync(HttpMethod.Get, "/api/bills?pageSize=50", adminToken);
        Assert.Equal(HttpStatusCode.OK, billsRes.StatusCode);
        var billsBody = await billsRes.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var items = billsBody.GetProperty("items").EnumerateArray().ToList();
        Assert.Contains(items, b => b.GetProperty("meterId").GetInt32() == 1 && b.GetProperty("consumptionKwh").GetDecimal() == 125.50m);
    }

    [Fact]
    public async Task MockPayment_EnforcesOwner_TracksFailedAndSucceeded_And_BlocksDuplicateSuccess()
    {
        var ownerToken = await LoginAsync("customer01@mdms.local", "Mdms@1234");

        int testBillId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MdmsDbContext>();
            var owner = db.Users.First(u => u.Email == "customer01@mdms.local");
            var meter = db.Meters.First(m => m.OwnerId == owner.Id);
            var billMonth = new DateTime(2098, 11, 1, 0, 0, 0, DateTimeKind.Utc);

            var existing = db.Bills.FirstOrDefault(b => b.MeterId == meter.Id && b.BillingMonth == billMonth);
            if (existing is not null)
            {
                var oldTxns = db.PaymentTransactions.Where(p => p.BillId == existing.Id).ToList();
                db.PaymentTransactions.RemoveRange(oldTxns);
                db.Bills.Remove(existing);
                await db.SaveChangesAsync();
            }

            var bill = new MDMS.Domain.Entities.Bill
            {
                CustomerId = owner.Id,
                MeterId = meter.Id,
                BillingMonth = billMonth,
                OpeningReading = 500m,
                ClosingReading = 600m,
                ConsumptionKwh = 100m,
                TariffPerKwh = 5m,
                TotalAmount = 500m,
                DueDate = billMonth.AddDays(30),
                Status = MDMS.Domain.Enums.BillStatus.Pending
            };
            db.Bills.Add(bill);
            await db.SaveChangesAsync();
            testBillId = bill.Id;
        }

        // Non-owner rejected with 403 (bill 13 belongs to another customer)
        var forbiddenRes = await SendJsonWithTokenAsync(
            HttpMethod.Post,
            "/api/bills/13/payments/mock",
            ownerToken,
            new { methodLabel = "UPI", simulateFailure = false });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenRes.StatusCode);

        // Simulated Failed outcome keeps bill Pending
        var failRes = await SendJsonWithTokenAsync(
            HttpMethod.Post,
            $"/api/bills/{testBillId}/payments/mock",
            ownerToken,
            new { methodLabel = "UPI", simulateFailure = true });
        var failBodyRaw = await failRes.Content.ReadAsStringAsync();
        Assert.True(failRes.StatusCode == HttpStatusCode.OK, $"Expected 200 OK, got {failRes.StatusCode}: {failBodyRaw}");
        var failBody = JsonSerializer.Deserialize<JsonElement>(failBodyRaw, JsonOptions);
        Assert.Equal("Failed", failBody.GetProperty("status").GetString());
        Assert.Equal("Pending", failBody.GetProperty("billStatus").GetString());

        // Successful outcome marks bill Paid
        var okRes = await SendJsonWithTokenAsync(
            HttpMethod.Post,
            $"/api/bills/{testBillId}/payments/mock",
            ownerToken,
            new { methodLabel = "Card", simulateFailure = false });
        Assert.Equal(HttpStatusCode.OK, okRes.StatusCode);
        var okBody = await okRes.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal("Succeeded", okBody.GetProperty("status").GetString());
        Assert.Equal("Paid", okBody.GetProperty("billStatus").GetString());

        // Second payment on already-paid bill blocked with 409 Conflict
        var dupPayRes = await SendJsonWithTokenAsync(
            HttpMethod.Post,
            $"/api/bills/{testBillId}/payments/mock",
            ownerToken,
            new { methodLabel = "Net Banking", simulateFailure = false });
        Assert.Equal(HttpStatusCode.Conflict, dupPayRes.StatusCode);

        // Bill details includes payment history
        var detailRes = await SendWithTokenAsync(HttpMethod.Get, $"/api/bills/{testBillId}", ownerToken);
        Assert.Equal(HttpStatusCode.OK, detailRes.StatusCode);
        var detailBody = await detailRes.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(2, detailBody.GetProperty("payments").GetArrayLength());

        // Owner can download payment receipt PDF; non-owner is rejected
        var receiptRes = await SendWithTokenAsync(HttpMethod.Get, $"/api/bills/{testBillId}/payments/receipt", ownerToken);
        Assert.Equal(HttpStatusCode.OK, receiptRes.StatusCode);
        Assert.Equal("application/pdf", receiptRes.Content.Headers.ContentType?.MediaType);
        var pdfBytes = await receiptRes.Content.ReadAsByteArrayAsync();
        Assert.True(pdfBytes.Length > 100);

        var otherReceiptRes = await SendWithTokenAsync(HttpMethod.Get, "/api/bills/13/payments/receipt", ownerToken);
        Assert.Equal(HttpStatusCode.Forbidden, otherReceiptRes.StatusCode);
    }

    [Fact]
    public async Task HighConsumptionAlert_CreatedOnlyWhenExceedingThreshold_And_ScopedByRole()
    {
        var zoneToken = await LoginAsync("zone.north@mdms.local", "Mdms@1234");
        var entToken = await LoginAsync("enterprise.admin@mdms.local", "Mdms@1234");
        var custToken = await LoginAsync("customer01@mdms.local", "Mdms@1234");

        int ownerMeterId;
        int otherZoneMeterId;
        var belowMonth = new DateTime(2097, 5, 1, 0, 0, 0, DateTimeKind.Utc);
        var aboveMonth = new DateTime(2097, 6, 1, 0, 0, 0, DateTimeKind.Utc);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MdmsDbContext>();
            var owner = db.Users.First(u => u.Email == "customer01@mdms.local");
            var ownerMeter = db.Meters.First(m => m.OwnerId == owner.Id);
            ownerMeterId = ownerMeter.Id;

            otherZoneMeterId = db.Meters.First(m => m.ZoneId != ownerMeter.ZoneId).Id;

            var zoneSetting = db.ZoneSettings.FirstOrDefault(z => z.ZoneId == ownerMeter.ZoneId);
            if (zoneSetting is null)
            {
                zoneSetting = new MDMS.Domain.Entities.ZoneSetting
                {
                    ZoneId = ownerMeter.ZoneId,
                    HighConsumptionThreshold = 200m,
                    LowConsumptionThreshold = 10m,
                    AbnormalReadingFrequencyHours = 24,
                    InactiveMeterDurationDays = 7
                };
                db.ZoneSettings.Add(zoneSetting);
            }
            else
            {
                zoneSetting.HighConsumptionThreshold = 200m;
            }

            var oldBills = db.Bills.Where(b => b.MeterId == ownerMeterId && (b.BillingMonth == belowMonth || b.BillingMonth == aboveMonth)).ToList();
            db.Bills.RemoveRange(oldBills);

            var oldReadings = db.MeterReadings.Where(r => r.MeterId == ownerMeterId && (r.ReadingTimestamp >= belowMonth && r.ReadingTimestamp < aboveMonth.AddMonths(1))).ToList();
            db.MeterReadings.RemoveRange(oldReadings);

            var oldAlerts = db.Alerts.Where(a => a.MeterId == ownerMeterId && a.Type == "HighConsumption").ToList();
            db.Alerts.RemoveRange(oldAlerts);

            db.MeterReadings.AddRange(
                new MDMS.Domain.Entities.MeterReading { MeterId = ownerMeterId, ReadingValue = 100m, ReadingTimestamp = belowMonth.AddDays(1), Source = "Test", Notes = "Open <= threshold" },
                new MDMS.Domain.Entities.MeterReading { MeterId = ownerMeterId, ReadingValue = 250m, ReadingTimestamp = belowMonth.AddDays(20), Source = "Test", Notes = "Close <= threshold (150 kWh)" },
                new MDMS.Domain.Entities.MeterReading { MeterId = ownerMeterId, ReadingValue = 300m, ReadingTimestamp = aboveMonth.AddDays(1), Source = "Test", Notes = "Open > threshold" },
                new MDMS.Domain.Entities.MeterReading { MeterId = ownerMeterId, ReadingValue = 550m, ReadingTimestamp = aboveMonth.AddDays(20), Source = "Test", Notes = "Close > threshold (250 kWh)" }
            );
            await db.SaveChangesAsync();
        }

        // Below threshold (150 kWh <= 200 kWh): no HighConsumption alert created
        var belowRes = await SendJsonWithTokenAsync(HttpMethod.Post, "/api/billing/generate", entToken, new { meterId = ownerMeterId, billingMonth = belowMonth });
        Assert.Equal(HttpStatusCode.Created, belowRes.StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MdmsDbContext>();
            Assert.False(db.Alerts.Any(a => a.MeterId == ownerMeterId && a.Type == "HighConsumption"));
        }

        // Above threshold (250 kWh > 200 kWh): HighConsumption alert created
        var aboveRes = await SendJsonWithTokenAsync(HttpMethod.Post, "/api/billing/generate", entToken, new { meterId = ownerMeterId, billingMonth = aboveMonth });
        Assert.Equal(HttpStatusCode.Created, aboveRes.StatusCode);

        // Customer sees own meter's alert via GET /api/alerts
        var custAlertsRes = await SendWithTokenAsync(HttpMethod.Get, "/api/alerts?pageSize=50", custToken);
        Assert.Equal(HttpStatusCode.OK, custAlertsRes.StatusCode);
        var custItems = (await custAlertsRes.Content.ReadFromJsonAsync<JsonElement>(JsonOptions)).GetProperty("items").EnumerateArray().ToList();
        Assert.Contains(custItems, a => a.GetProperty("meterId").GetInt32() == ownerMeterId && a.GetProperty("consumptionKwh").GetDecimal() == 250m && a.GetProperty("thresholdKwh").GetDecimal() == 200m);
        Assert.DoesNotContain(custItems, a => a.TryGetProperty("meterId", out var m) && m.ValueKind == JsonValueKind.Number && m.GetInt32() == otherZoneMeterId);

        // Zone Admin cannot query another zone's alerts
        var zoneForbidden = await SendWithTokenAsync(HttpMethod.Get, "/api/alerts?zoneId=2", zoneToken);
        Assert.Equal(HttpStatusCode.Forbidden, zoneForbidden.StatusCode);

        // Enterprise Admin sees alerts across zones
        var entAlertsRes = await SendWithTokenAsync(HttpMethod.Get, "/api/alerts?pageSize=50", entToken);
        Assert.Equal(HttpStatusCode.OK, entAlertsRes.StatusCode);
    }

    private async Task<string> LoginAsync(string email, string password)
    {
        var res = await _client.PostAsJsonAsync("/api/auth/login", new { email, password });
        res.EnsureSuccessStatusCode();
        var body = await res.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        return body.GetProperty("accessToken").GetString()!;
    }

    private async Task<HttpResponseMessage> SendWithTokenAsync(HttpMethod method, string url, string token)
    {
        using var req = new HttpRequestMessage(method, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(req);
    }

    private async Task<HttpResponseMessage> SendJsonWithTokenAsync(HttpMethod method, string url, string token, object payload)
    {
        using var req = new HttpRequestMessage(method, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        req.Content = JsonContent.Create(payload);
        return await _client.SendAsync(req);
    }
}
