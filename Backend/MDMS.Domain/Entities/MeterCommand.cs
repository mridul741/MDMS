using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

public sealed class MeterCommand
{
    public int Id { get; set; }
    public int BulkCommandRequestId { get; set; }
    public int MeterId { get; set; }
    public MeterCommandType CommandType { get; set; }
    public MeterCommandStatus Status { get; set; } = MeterCommandStatus.Pending;
    public int AttemptCount { get; set; }
    public string? ResultMessage { get; set; }
    public decimal? ReadingValue { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? ProcessedAtUtc { get; set; }

    public BulkCommandRequest BulkCommandRequest { get; set; } = null!;
    public Meter Meter { get; set; } = null!;
}
