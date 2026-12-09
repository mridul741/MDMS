using System.ComponentModel.DataAnnotations;

namespace MDMS.Application.DTOs.Bills;

public sealed record BillSummaryDto(
    int Id,
    int MeterId,
    string MeterNumber,
    DateTime BillingMonth,
    decimal TotalAmount,
    DateTime DueDate,
    string Status,
    DateTime? PaidOnDate,
    decimal? ConsumptionKwh = null);

public sealed class GenerateBillRequestDto
{
    [Range(1, int.MaxValue)]
    public int MeterId { get; set; }

    [Required]
    public DateTime BillingMonth { get; set; }
}

public sealed record GeneratedBillDto(
    int Id,
    int MeterId,
    string MeterNumber,
    int CustomerId,
    string CustomerName,
    DateTime BillingMonth,
    decimal OpeningReading,
    decimal ClosingReading,
    decimal ConsumptionKwh,
    decimal TariffPerKwh,
    decimal TotalAmount,
    DateTime DueDate,
    string Status);

public sealed record BillDayDto(
    DateTime Date,
    decimal Reading,
    decimal ConsumptionKwh,
    decimal Cost);

public sealed record PaymentTransactionDto(
    int Id,
    int BillId,
    string ReferenceNumber,
    decimal Amount,
    string MethodLabel,
    string Status,
    string? FailureReason,
    DateTime CreatedAtUtc);

public sealed class MockPaymentRequestDto
{
    [Required, MaxLength(30)]
    public string MethodLabel { get; set; } = "UPI";

    public bool SimulateFailure { get; set; }
}

public sealed record MockPaymentResponseDto(
    int TransactionId,
    int BillId,
    string ReferenceNumber,
    decimal Amount,
    string MethodLabel,
    string Status,
    string? FailureReason,
    string BillStatus,
    DateTime CreatedAtUtc);

public sealed record CreateRazorpayOrderResponseDto(
    string OrderId,
    int AmountPaise,
    string Currency,
    string KeyId,
    int BillId,
    string BillNumber,
    string CustomerName,
    string CustomerEmail);

public sealed class VerifyRazorpayPaymentRequestDto
{
    [Required]
    public string RazorpayOrderId { get; set; } = string.Empty;

    [Required]
    public string RazorpayPaymentId { get; set; } = string.Empty;

    [Required]
    public string RazorpaySignature { get; set; } = string.Empty;
}

public sealed record BillDetailDto(
    int Id,
    int CustomerId,
    string CustomerName,
    string ZoneName,
    int MeterId,
    string MeterNumber,
    DateTime BillingMonth,
    decimal TotalAmount,
    DateTime DueDate,
    string Status,
    DateTime? PaidOnDate,
    IReadOnlyList<BillDayDto> Days,
    IReadOnlyList<PaymentTransactionDto>? Payments = null);
