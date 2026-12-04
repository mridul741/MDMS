using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MDMS.API.Tests;

public sealed class SecurityAndRulesTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public SecurityAndRulesTests(WebApplicationFactory<Program> factory)
    {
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
