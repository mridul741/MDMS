using MDMS.Application.DTOs.Bills;
using MDMS.Application.DTOs.Common;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Services;

public sealed class BillingService : IBillingService
{
    private readonly MdmsDbContext _db;

    public BillingService(MdmsDbContext db)
    {
        _db = db;
    }

    public async Task<GeneratedBillDto> GenerateBillAsync(
        GenerateBillRequestDto request,
        CurrentUserContext actor,
        CancellationToken ct = default)
    {
        var meter = await _db.Meters
            .Include(m => m.Owner)
            .FirstOrDefaultAsync(m => m.Id == request.MeterId, ct)
            ?? throw new KeyNotFoundException($"Meter {request.MeterId} was not found.");

        if (actor.Role == "ZoneAdmin" && meter.ZoneId != actor.ZoneId)
        {
            throw new UnauthorizedAccessException("Zone Admin can only generate bills for meters in their assigned zone.");
        }

        var normalizedMonth = new DateTime(request.BillingMonth.Year, request.BillingMonth.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var nextMonth = normalizedMonth.AddMonths(1);

        var alreadyExists = await _db.Bills
            .AsNoTracking()
            .AnyAsync(b => b.MeterId == meter.Id && b.BillingMonth == normalizedMonth, ct);

        if (alreadyExists)
        {
            throw new InvalidOperationException(
                $"A bill has already been generated for meter {meter.MeterNumber} for {normalizedMonth:MMMM yyyy}.");
        }

        var periodReadings = await _db.MeterReadings
            .AsNoTracking()
            .Where(r => r.MeterId == meter.Id && r.ReadingTimestamp >= normalizedMonth && r.ReadingTimestamp < nextMonth)
            .OrderBy(r => r.ReadingTimestamp)
            .Select(r => new { r.ReadingValue, r.ReadingTimestamp })
            .ToListAsync(ct);

        if (periodReadings.Count == 0)
        {
            throw new ArgumentException(
                $"No persisted meter readings found for meter {meter.MeterNumber} in {normalizedMonth:MMMM yyyy}.");
        }

        decimal openingReading;
        decimal closingReading = periodReadings[^1].ReadingValue;

        if (periodReadings.Count >= 2)
        {
            openingReading = periodReadings[0].ReadingValue;
        }
        else
        {
            var priorReading = await _db.MeterReadings
                .AsNoTracking()
                .Where(r => r.MeterId == meter.Id && r.ReadingTimestamp < normalizedMonth)
                .OrderByDescending(r => r.ReadingTimestamp)
                .Select(r => (decimal?)r.ReadingValue)
                .FirstOrDefaultAsync(ct);

            openingReading = priorReading ?? 0m;
        }

        if (closingReading < openingReading)
        {
            throw new ArgumentException(
                $"Closing reading ({closingReading}) cannot be less than opening reading ({openingReading}).");
        }

        var consumptionKwh = Math.Round(closingReading - openingReading, 2, MidpointRounding.AwayFromZero);

        var tariffPerKwh = await _db.EnterpriseSettings
            .AsNoTracking()
            .Select(s => (decimal?)s.FixedTariffPerKwh)
            .FirstOrDefaultAsync(ct) ?? 5.00m;

        var totalAmount = Math.Round(consumptionKwh * tariffPerKwh, 2, MidpointRounding.AwayFromZero);

        var bill = new Bill
        {
            CustomerId = meter.OwnerId,
            MeterId = meter.Id,
            BillingMonth = normalizedMonth,
            OpeningReading = openingReading,
            ClosingReading = closingReading,
            ConsumptionKwh = consumptionKwh,
            TariffPerKwh = tariffPerKwh,
            TotalAmount = totalAmount,
            DueDate = normalizedMonth.AddMonths(1).AddDays(14),
            Status = BillStatus.Pending
        };

        _db.Bills.Add(bill);

        var thresholdKwh = await _db.ZoneSettings
            .AsNoTracking()
            .Where(z => z.ZoneId == meter.ZoneId)
            .Select(z => (decimal?)z.HighConsumptionThreshold)
            .FirstOrDefaultAsync(ct);

        if (thresholdKwh.HasValue && thresholdKwh.Value > 0m && consumptionKwh > thresholdKwh.Value)
        {
            var isCritical = consumptionKwh >= thresholdKwh.Value * 1.5m;
            _db.Alerts.Add(new Alert
            {
                ZoneId = meter.ZoneId,
                MeterId = meter.Id,
                CustomerId = meter.OwnerId,
                Title = $"High Consumption Alert — {meter.MeterNumber}",
                Message = $"Period consumption {consumptionKwh:N2} kWh exceeded zone threshold {thresholdKwh.Value:N2} kWh for {normalizedMonth:MMMM yyyy}.",
                Type = "HighConsumption",
                Severity = isCritical ? AlertSeverity.Critical : AlertSeverity.Warning,
                Status = AlertStatus.Open,
                ConsumptionKwh = consumptionKwh,
                ThresholdKwh = thresholdKwh.Value,
                Timestamp = DateTime.UtcNow
            });
        }

        var actorName = await _db.Users
            .Where(u => u.Id == actor.DomainUserId)
            .Select(u => u.Name)
            .FirstOrDefaultAsync(ct) ?? actor.Role;

        _db.AuditLogs.Add(new AuditLog
        {
            LogCode = $"BIL-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Random.Shared.Next(1000, 9999)}",
            UserId = actor.DomainUserId,
            UserName = actorName,
            Action = "Generate Bill",
            Resource = $"Meter {meter.MeterNumber} ({normalizedMonth:yyyy-MM}) -> ₹{totalAmount:N2}",
            Timestamp = DateTime.UtcNow,
            Status = AuditStatus.Success
        });

        await _db.SaveChangesAsync(ct);

        return new GeneratedBillDto(
            bill.Id,
            meter.Id,
            meter.MeterNumber,
            meter.OwnerId,
            meter.Owner.Name,
            bill.BillingMonth,
            openingReading,
            closingReading,
            consumptionKwh,
            tariffPerKwh,
            bill.TotalAmount,
            bill.DueDate,
            bill.Status.ToString());
    }

    public async Task<PagedResultDto<BillSummaryDto>> GetScopedBillsAsync(
        CurrentUserContext actor,
        int? zoneId = null,
        int? customerId = null,
        string? status = null,
        int page = 1,
        int pageSize = 10,
        string? search = null,
        string? sortBy = null,
        string? sortDir = null,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Bills
            .AsNoTracking()
            .Include(b => b.Meter)
            .AsQueryable();

        if (actor.Role is "Customer" or "EndUser")
        {
            query = query.Where(b => b.CustomerId == actor.DomainUserId);
        }
        else if (actor.Role == "ZoneAdmin")
        {
            var effectiveZoneId = actor.ZoneId
                ?? throw new UnauthorizedAccessException("Zone Admin has no assigned zone.");
            if (zoneId.HasValue && zoneId.Value != effectiveZoneId)
            {
                throw new UnauthorizedAccessException("Zone Admin cannot access another zone's bills.");
            }
            query = query.Where(b => b.Meter.ZoneId == effectiveZoneId);
            if (customerId.HasValue)
            {
                query = query.Where(b => b.CustomerId == customerId.Value);
            }
        }
        else if (actor.Role == "EnterpriseAdmin")
        {
            if (zoneId.HasValue)
            {
                query = query.Where(b => b.Meter.ZoneId == zoneId.Value);
            }
            if (customerId.HasValue)
            {
                query = query.Where(b => b.CustomerId == customerId.Value);
            }
        }
        else
        {
            throw new UnauthorizedAccessException("Role is not authorized to view bills.");
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<BillStatus>(status, true, out var parsedStatus))
        {
            query = query.Where(b => b.Status == parsedStatus);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(b => b.Meter.MeterNumber.ToLower().Contains(term));
        }

        var isAsc = string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase);
        query = (sortBy ?? "billingMonth").ToLowerInvariant() switch
        {
            "meternumber" => isAsc ? query.OrderBy(b => b.Meter.MeterNumber) : query.OrderByDescending(b => b.Meter.MeterNumber),
            "duedate" => isAsc ? query.OrderBy(b => b.DueDate) : query.OrderByDescending(b => b.DueDate),
            "totalamount" => isAsc ? query.OrderBy(b => b.TotalAmount) : query.OrderByDescending(b => b.TotalAmount),
            "status" => isAsc ? query.OrderBy(b => b.Status) : query.OrderByDescending(b => b.Status),
            _ => isAsc ? query.OrderBy(b => b.BillingMonth).ThenBy(b => b.Id) : query.OrderByDescending(b => b.BillingMonth).ThenByDescending(b => b.Id)
        };

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(b => new BillSummaryDto(
                b.Id,
                b.MeterId,
                b.Meter.MeterNumber,
                b.BillingMonth,
                b.TotalAmount,
                b.DueDate,
                b.Status.ToString(),
                b.PaidOnDate,
                b.ConsumptionKwh))
            .ToListAsync(ct);

        return new PagedResultDto<BillSummaryDto>(items, totalCount, page, pageSize);
    }
}
