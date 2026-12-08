using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

public sealed class Bill
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public int MeterId { get; set; }
    public DateTime BillingMonth { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime DueDate { get; set; }
    public BillStatus Status { get; set; }
    public DateTime? PaidOnDate { get; set; }
    public decimal? OpeningReading { get; set; }
    public decimal? ClosingReading { get; set; }
    public decimal? ConsumptionKwh { get; set; }
    public decimal? TariffPerKwh { get; set; }

    public User Customer { get; set; } = null!;
    public Meter Meter { get; set; } = null!;
    public ICollection<BillDay> BillDays { get; set; } = new List<BillDay>();
    public ICollection<PaymentTransaction> PaymentTransactions { get; set; } = new List<PaymentTransaction>();
}
