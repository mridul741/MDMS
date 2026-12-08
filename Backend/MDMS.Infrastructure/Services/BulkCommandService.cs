using MDMS.Application.DTOs.MeterCommands;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Services;

public sealed class BulkCommandService : IBulkCommandService
{
    private readonly MdmsDbContext _db;
    private readonly IRabbitMqPublisher _publisher;

    public BulkCommandService(MdmsDbContext db, IRabbitMqPublisher publisher)
    {
        _db = db;
        _publisher = publisher;
    }

    public async Task<BulkCommandSummaryDto> CreateBulkCommandAsync(
        BulkMeterCommandRequestDto request,
        CurrentUserContext actor,
        CancellationToken ct = default)
    {
        if (actor.Role != "ZoneAdmin" && actor.Role != "EnterpriseAdmin")
        {
            throw new UnauthorizedAccessException("Only Zone Admin or Enterprise Admin can submit bulk meter commands.");
        }

        if (request.MeterIds is null || request.MeterIds.Count == 0)
        {
            throw new ArgumentException("At least one meter must be selected.");
        }

        if (!Enum.TryParse<MeterCommandType>(request.CommandType.Trim(), ignoreCase: true, out var commandType))
        {
            throw new ArgumentException("CommandType must be 'PingMeter' or 'RequestLatestReading'.");
        }

        var distinctMeterIds = request.MeterIds.Distinct().ToList();
        var meters = await _db.Meters
            .Where(m => distinctMeterIds.Contains(m.Id))
            .Select(m => new { m.Id, m.MeterNumber, m.ZoneId })
            .ToListAsync(ct);

        if (meters.Count != distinctMeterIds.Count)
        {
            var foundIds = meters.Select(m => m.Id).ToHashSet();
            var missing = distinctMeterIds.Where(id => !foundIds.Contains(id));
            throw new ArgumentException($"Meter ID(s) not found: {string.Join(", ", missing)}.");
        }

        if (actor.Role == "ZoneAdmin")
        {
            var actorZoneId = actor.ZoneId ?? throw new UnauthorizedAccessException("Zone Admin has no assigned zone.");
            if (meters.Any(m => m.ZoneId != actorZoneId))
            {
                throw new UnauthorizedAccessException("Zone Admin cannot submit bulk commands for meters outside their assigned zone.");
            }
        }

        var now = DateTime.UtcNow;
        var entity = new BulkCommandRequest
        {
            RequestedByUserId = actor.DomainUserId,
            ZoneId = actor.Role == "ZoneAdmin" ? actor.ZoneId : null,
            CommandType = commandType,
            Status = MeterCommandStatus.Pending,
            CreatedAtUtc = now
        };

        foreach (var meter in meters)
        {
            entity.Commands.Add(new MeterCommand
            {
                MeterId = meter.Id,
                CommandType = commandType,
                Status = MeterCommandStatus.Pending,
                AttemptCount = 0,
                CreatedAtUtc = now
            });
        }

        var actorName = await _db.Users
            .Where(u => u.Id == actor.DomainUserId)
            .Select(u => u.Name)
            .FirstOrDefaultAsync(ct) ?? actor.Role;

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        _db.BulkCommandRequests.Add(entity);
        _db.AuditLogs.Add(new AuditLog
        {
            LogCode = $"LOG-{now:yyyyMMddHHmmssff}-{Random.Shared.Next(10, 99)}",
            Timestamp = now,
            UserId = actor.DomainUserId,
            UserName = actorName,
            Action = "BulkCommandCreate",
            Resource = $"{commandType} ({meters.Count} meters)",
            Status = AuditStatus.Success
        });
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var anyQueued = false;
        foreach (var cmd in entity.Commands)
        {
            var published = await _publisher.PublishMeterCommandAsync(
                new MeterCommandMessage(cmd.Id, entity.Id, cmd.MeterId, cmd.CommandType.ToString()),
                ct);
            if (published)
            {
                cmd.Status = MeterCommandStatus.Queued;
                anyQueued = true;
            }
        }

        if (anyQueued)
        {
            entity.Status = MeterCommandStatus.Queued;
            await _db.SaveChangesAsync(ct);
        }

        return MapSummary(entity, entity.Commands.ToList());
    }

    public async Task<BulkCommandSummaryDto?> GetBulkCommandSummaryAsync(
        int requestId,
        CurrentUserContext actor,
        CancellationToken ct = default)
    {
        var req = await _db.BulkCommandRequests
            .AsNoTracking()
            .Include(r => r.Commands)
            .ThenInclude(c => c.Meter)
            .FirstOrDefaultAsync(r => r.Id == requestId, ct);

        if (req is null)
        {
            return null;
        }

        EnsureScope(req, actor);
        return MapSummary(req, req.Commands.ToList());
    }

    public async Task<IReadOnlyList<MeterCommandItemDto>?> GetBulkCommandItemsAsync(
        int requestId,
        CurrentUserContext actor,
        CancellationToken ct = default)
    {
        var req = await _db.BulkCommandRequests
            .AsNoTracking()
            .Include(r => r.Commands)
                .ThenInclude(c => c.Meter)
                    .ThenInclude(m => m.Zone)
            .FirstOrDefaultAsync(r => r.Id == requestId, ct);

        if (req is null)
        {
            return null;
        }

        EnsureScope(req, actor);

        return req.Commands
            .OrderBy(c => c.Id)
            .Select(c => new MeterCommandItemDto(
                c.Id,
                c.BulkCommandRequestId,
                c.MeterId,
                c.Meter.MeterNumber,
                c.Meter.Zone.Name,
                c.CommandType.ToString(),
                c.Status.ToString(),
                c.AttemptCount,
                c.ResultMessage,
                c.ReadingValue,
                c.CreatedAtUtc,
                c.ProcessedAtUtc))
            .ToList();
    }

    private static void EnsureScope(BulkCommandRequest req, CurrentUserContext actor)
    {
        if (actor.Role == "EnterpriseAdmin")
        {
            return;
        }

        if (actor.Role != "ZoneAdmin")
        {
            throw new UnauthorizedAccessException("Access denied.");
        }

        var actorZoneId = actor.ZoneId ?? throw new UnauthorizedAccessException("Zone Admin has no assigned zone.");
        if (req.ZoneId.HasValue && req.ZoneId.Value != actorZoneId)
        {
            throw new UnauthorizedAccessException("Zone Admin cannot view bulk commands from another zone.");
        }

        if (req.Commands.Any(c => c.Meter != null && c.Meter.ZoneId != actorZoneId))
        {
            throw new UnauthorizedAccessException("Zone Admin cannot view bulk commands from another zone.");
        }
    }

    private static BulkCommandSummaryDto MapSummary(BulkCommandRequest req, IReadOnlyList<MeterCommand> commands)
    {
        return new BulkCommandSummaryDto(
            req.Id,
            req.CommandType.ToString(),
            req.Status.ToString(),
            commands.Count,
            commands.Count(c => c.Status == MeterCommandStatus.Pending),
            commands.Count(c => c.Status == MeterCommandStatus.Queued),
            commands.Count(c => c.Status == MeterCommandStatus.Processing),
            commands.Count(c => c.Status == MeterCommandStatus.Succeeded),
            commands.Count(c => c.Status == MeterCommandStatus.Failed),
            req.CreatedAtUtc,
            req.CompletedAtUtc);
    }
}
