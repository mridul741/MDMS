using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

public sealed class PaymentTransaction
{
    public int Id { get; set; }
    public int BillId { get; set; }
    public int CustomerId { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string MethodLabel { get; set; } = string.Empty;
    public PaymentTransactionStatus Status { get; set; }
    public string? FailureReason { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public Bill Bill { get; set; } = null!;
    public User Customer { get; set; } = null!;
}
