using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

public sealed class BulkCommandRequest
{
    public int Id { get; set; }
    public int RequestedByUserId { get; set; }
    public int? ZoneId { get; set; }
    public MeterCommandType CommandType { get; set; }
    public MeterCommandStatus Status { get; set; } = MeterCommandStatus.Pending;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

    public User RequestedByUser { get; set; } = null!;
    public Zone? Zone { get; set; }
    public ICollection<MeterCommand> Commands { get; set; } = new List<MeterCommand>();
}
