using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

public sealed class Alert
{
    public int Id { get; set; }
    public int ZoneId { get; set; }
    public int? MeterId { get; set; }
    public int? CustomerId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public AlertSeverity Severity { get; set; }
    public AlertStatus Status { get; set; } = AlertStatus.Open;
    public decimal? ConsumptionKwh { get; set; }
    public decimal? ThresholdKwh { get; set; }
    public DateTime Timestamp { get; set; }

    public Zone Zone { get; set; } = null!;
    public Meter? Meter { get; set; }
    public User? Customer { get; set; }
}
