using MDMS.Application.Interfaces;
using MDMS.Application.Settings;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MDMS.Worker;

public sealed class MeterCommandProcessor
{
    private readonly MdmsDbContext _db;
    private readonly RabbitMqSettings _settings;
    private readonly ILogger<MeterCommandProcessor> _logger;

    public MeterCommandProcessor(
        MdmsDbContext db,
        IOptions<RabbitMqSettings> settings,
        ILogger<MeterCommandProcessor> logger)
    {
        _db = db;
        _settings = settings.Value;
        _logger = logger;
    }

    /// <summary>
    /// Processes a single MeterCommand idempotently and persists the outcome to PostgreSQL.
    /// Returns true if the message should be ACKed (completed, idempotently skipped, or max retries exhausted).
    /// </summary>
    public async Task<bool> ProcessAsync(MeterCommandMessage message, CancellationToken ct = default)
    {
        var command = await _db.MeterCommands
            .Include(c => c.Meter)
            .FirstOrDefaultAsync(c => c.Id == message.MeterCommandId, ct);

        if (command is null)
        {
            _logger.LogWarning("MeterCommand {MeterCommandId} not found in database; acknowledging message.", message.MeterCommandId);
            return true;
        }

        // Idempotency guard: duplicate delivery for an already-completed command must not re-run.
        if (command.Status == MeterCommandStatus.Succeeded)
        {
            _logger.LogInformation("MeterCommand {MeterCommandId} already Succeeded; skipping duplicate delivery.", command.Id);
            return true;
        }

        command.Status = MeterCommandStatus.Processing;
        command.AttemptCount += 1;
        await _db.SaveChangesAsync(ct);

        try
        {
            var meter = command.Meter
                ?? throw new InvalidOperationException($"Meter {command.MeterId} not found.");

            if (command.CommandType == MeterCommandType.PingMeter)
            {
                if (meter.Status == EntityStatus.Deactivated)
                {
                    command.Status = MeterCommandStatus.Failed;
                    command.ResultMessage = $"Ping failed: Meter {meter.MeterNumber} is Deactivated.";
                }
                else
                {
                    command.Status = MeterCommandStatus.Succeeded;
                    command.ResultMessage = $"Ping succeeded: Gateway reachable for {meter.MeterNumber}.";
                }
            }
            else if (command.CommandType == MeterCommandType.RequestLatestReading)
            {
                var latestReading = await _db.MeterReadings
                    .AsNoTracking()
                    .Where(r => r.MeterId == meter.Id)
                    .OrderByDescending(r => r.ReadingTimestamp)
                    .Select(r => (decimal?)r.ReadingValue)
                    .FirstOrDefaultAsync(ct) ?? meter.LastReading;

                command.ReadingValue = latestReading;
                command.Status = MeterCommandStatus.Succeeded;
                command.ResultMessage = $"Latest reading retrieved: {latestReading:N2} kWh.";
            }
            else
            {
                command.Status = MeterCommandStatus.Failed;
                command.ResultMessage = $"Unsupported command type: {command.CommandType}.";
            }

            command.ProcessedAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
            await UpdateParentRequestStatusAsync(command.BulkCommandRequestId, ct);
            return true;
        }
        catch (Exception ex) when (command.AttemptCount < Math.Max(1, _settings.MaxRetryAttempts))
        {
            _logger.LogWarning(
                ex,
                "Transient error processing MeterCommand {MeterCommandId} on attempt {Attempt}; will requeue.",
                command.Id,
                command.AttemptCount);
            command.Status = MeterCommandStatus.Queued;
            command.ResultMessage = $"Retry {command.AttemptCount}: {ex.Message}";
            await _db.SaveChangesAsync(ct);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "MeterCommand {MeterCommandId} failed after {Attempt} attempt(s).",
                command.Id,
                command.AttemptCount);
            command.Status = MeterCommandStatus.Failed;
            command.ResultMessage = $"Failed after {command.AttemptCount} attempt(s): {ex.Message}";
            command.ProcessedAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
            await UpdateParentRequestStatusAsync(command.BulkCommandRequestId, ct);
            return true;
        }
    }

    private async Task UpdateParentRequestStatusAsync(int requestId, CancellationToken ct)
    {
        var hasInFlight = await _db.MeterCommands
            .AsNoTracking()
            .AnyAsync(c =>
                c.BulkCommandRequestId == requestId &&
                c.Status != MeterCommandStatus.Succeeded &&
                c.Status != MeterCommandStatus.Failed, ct);

        if (hasInFlight)
        {
            await _db.BulkCommandRequests
                .Where(r => r.Id == requestId && r.Status != MeterCommandStatus.Processing)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, MeterCommandStatus.Processing), ct);
            return;
        }

        var hasFailed = await _db.MeterCommands
            .AsNoTracking()
            .AnyAsync(c => c.BulkCommandRequestId == requestId && c.Status == MeterCommandStatus.Failed, ct);

        var finalStatus = hasFailed ? MeterCommandStatus.Failed : MeterCommandStatus.Succeeded;
        var completedAt = DateTime.UtcNow;

        await _db.BulkCommandRequests
            .Where(r => r.Id == requestId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Status, finalStatus)
                .SetProperty(r => r.CompletedAtUtc, completedAt), ct);
    }
}
