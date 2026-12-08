using System.ComponentModel.DataAnnotations;

namespace MDMS.Application.DTOs.MeterCommands;

public sealed class BulkMeterCommandRequestDto
{
    [Required, MinLength(1)]
    public List<int> MeterIds { get; set; } = new();

    [Required, MaxLength(40)]
    public string CommandType { get; set; } = string.Empty;
}

public sealed record BulkCommandSummaryDto(
    int RequestId,
    string CommandType,
    string Status,
    int TotalCommands,
    int PendingCount,
    int QueuedCount,
    int ProcessingCount,
    int SucceededCount,
    int FailedCount,
    DateTime CreatedAtUtc,
    DateTime? CompletedAtUtc);

public sealed record MeterCommandItemDto(
    int Id,
    int BulkCommandRequestId,
    int MeterId,
    string MeterNumber,
    string ZoneName,
    string CommandType,
    string Status,
    int AttemptCount,
    string? ResultMessage,
    decimal? ReadingValue,
    DateTime CreatedAtUtc,
    DateTime? ProcessedAtUtc);
