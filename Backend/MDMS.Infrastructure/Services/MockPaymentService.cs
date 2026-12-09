using MDMS.Application.DTOs.Bills;
using MDMS.Application.DTOs.Operations;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;

namespace MDMS.Infrastructure.Services;

public sealed class MockPaymentService : IMockPaymentService
{
    private readonly MdmsDbContext _db;

    public MockPaymentService(MdmsDbContext db)
    {
        _db = db;
    }

    public async Task<MockPaymentResponseDto> ProcessMockPaymentAsync(
        int billId,
        MockPaymentRequestDto request,
        CurrentUserContext actor,
        CancellationToken ct = default)
    {
        var normalizedMethod = NormalizeMethod(request.MethodLabel);

        var bill = await _db.Bills
            .Include(b => b.Meter)
            .FirstOrDefaultAsync(b => b.Id == billId, ct)
            ?? throw new KeyNotFoundException($"Bill {billId} was not found.");

        if (bill.CustomerId != actor.DomainUserId)
        {
            throw new UnauthorizedAccessException("Only the bill owner can pay this bill.");
        }

        var alreadySucceeded = bill.Status == BillStatus.Paid || await _db.PaymentTransactions
            .AsNoTracking()
            .AnyAsync(p => p.BillId == bill.Id && p.Status == PaymentTransactionStatus.Succeeded, ct);

        if (alreadySucceeded)
        {
            throw new InvalidOperationException($"Bill #{bill.Id} is already paid.");
        }

        var now = DateTime.UtcNow;
        var status = request.SimulateFailure
            ? PaymentTransactionStatus.Failed
            : PaymentTransactionStatus.Succeeded;

        var failureReason = status == PaymentTransactionStatus.Failed
            ? "Simulated payment gateway decline."
            : null;

        var transaction = new PaymentTransaction
        {
            BillId = bill.Id,
            CustomerId = bill.CustomerId,
            ReferenceNumber = $"MOCK-{now:yyyyMMddHHmmss}-{Random.Shared.Next(1000, 9999)}",
            Amount = bill.TotalAmount,
            MethodLabel = normalizedMethod,
            Status = status,
            FailureReason = failureReason,
            CreatedAtUtc = now
        };

        _db.PaymentTransactions.Add(transaction);

        if (status == PaymentTransactionStatus.Succeeded)
        {
            bill.Status = BillStatus.Paid;
            bill.PaidOnDate = now;
        }

        var actorName = await _db.Users
            .Where(u => u.Id == actor.DomainUserId)
            .Select(u => u.Name)
            .FirstOrDefaultAsync(ct) ?? actor.Role;

        _db.AuditLogs.Add(new AuditLog
        {
            LogCode = $"PAY-{now:yyyyMMddHHmmssfff}-{Random.Shared.Next(1000, 9999)}",
            UserId = actor.DomainUserId,
            UserName = actorName,
            Action = "Mock Bill Payment",
            Resource = $"Bill #{bill.Id} ({bill.Meter.MeterNumber}) via {normalizedMethod} -> {status}",
            Timestamp = now,
            Status = status == PaymentTransactionStatus.Succeeded ? AuditStatus.Success : AuditStatus.Failed
        });

        await _db.SaveChangesAsync(ct);

        return new MockPaymentResponseDto(
            transaction.Id,
            bill.Id,
            transaction.ReferenceNumber,
            transaction.Amount,
            transaction.MethodLabel,
            transaction.Status.ToString(),
            transaction.FailureReason,
            bill.Status.ToString(),
            transaction.CreatedAtUtc);
    }

    private static string NormalizeMethod(string? methodLabel)
    {
        if (string.IsNullOrWhiteSpace(methodLabel))
        {
            throw new ArgumentException("Payment method is required (UPI, Card, or Net Banking).");
        }

        return methodLabel.Trim().ToLowerInvariant() switch
        {
            "upi" => "UPI",
            "card" => "Card",
            "net banking" or "netbanking" => "Net Banking",
            _ => throw new ArgumentException("MethodLabel must be UPI, Card, or Net Banking.")
        };
    }

    public async Task<FileExportResultDto> GeneratePaymentReceiptPdfAsync(
        int billId,
        int? transactionId,
        CurrentUserContext actor,
        CancellationToken ct = default)
    {
        var bill = await _db.Bills
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.Meter)
                .ThenInclude(m => m.Zone)
            .Include(b => b.PaymentTransactions)
            .FirstOrDefaultAsync(b => b.Id == billId, ct)
            ?? throw new KeyNotFoundException($"Bill {billId} was not found.");

        if (actor.Role is "Customer" or "EndUser" && bill.CustomerId != actor.DomainUserId)
        {
            throw new UnauthorizedAccessException("You cannot download another customer's payment receipt.");
        }
        if (actor.Role == "ZoneAdmin" && bill.Meter.ZoneId != actor.ZoneId)
        {
            throw new UnauthorizedAccessException("Zone Admin cannot download a payment receipt from another zone.");
        }

        var txn = transactionId.HasValue
            ? bill.PaymentTransactions.FirstOrDefault(p => p.Id == transactionId.Value && p.Status == PaymentTransactionStatus.Succeeded)
            : bill.PaymentTransactions
                .Where(p => p.Status == PaymentTransactionStatus.Succeeded)
                .OrderByDescending(p => p.CreatedAtUtc)
                .FirstOrDefault();

        if (txn is null && (transactionId.HasValue || bill.Status != BillStatus.Paid))
        {
            throw new ArgumentException("No completed payment transaction found for this bill.");
        }

        var receiptRef = txn?.ReferenceNumber ?? $"HIST-{bill.Id:D4}-{(bill.PaidOnDate ?? bill.BillingMonth):yyyyMMdd}";
        var receiptMethod = txn?.MethodLabel ?? "Recorded Payment";
        var receiptAmount = txn?.Amount ?? bill.TotalAmount;
        var receiptStatus = txn?.Status.ToString() ?? "Succeeded";
        var receiptDate = txn?.CreatedAtUtc ?? bill.PaidOnDate ?? bill.BillingMonth;

        var pdfBytes = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(28);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Column(col =>
                {
                    col.Item().Text("MDMS — Official Payment Receipt").Bold().FontSize(18);
                    col.Item().Text($"Receipt Ref: {receiptRef} | Paid: {receiptDate:yyyy-MM-dd HH:mm:ss} UTC")
                        .FontSize(9).FontColor(Colors.Grey.Darken1);
                });

                page.Content().PaddingVertical(16).Column(col =>
                {
                    col.Spacing(10);
                    col.Item().Text($"Bill ID: BILL-{bill.Id:D4} ({bill.BillingMonth:MMMM yyyy})").Bold();

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(2);
                            c.RelativeColumn(3);
                        });

                        void AddRow(string label, string value)
                        {
                            table.Cell().PaddingVertical(4).Text(label).Bold();
                            table.Cell().PaddingVertical(4).Text(value);
                        }

                        AddRow("Customer", $"{bill.Customer.Name} ({bill.Customer.Email})");
                        AddRow("Meter Number", bill.Meter.MeterNumber);
                        AddRow("Zone", bill.Meter.Zone.Name);
                        AddRow("Billing Period", bill.BillingMonth.ToString("MMMM yyyy"));
                        AddRow("Payment Method", receiptMethod);
                        AddRow("Amount Paid", $"INR {receiptAmount:N2}");
                        AddRow("Payment Status", receiptStatus);
                        AddRow("Reference Number", receiptRef);
                        AddRow("Transaction Date (UTC)", receiptDate.ToString("yyyy-MM-dd HH:mm:ss"));
                    });
                });

                page.Footer().AlignCenter().Text("Thank you for your payment. This is a system-generated MDMS receipt.")
                    .FontSize(9).FontColor(Colors.Grey.Darken1);
            });
        }).GeneratePdf();

        return new FileExportResultDto(pdfBytes, "application/pdf", $"MDMS_Receipt_{receiptRef}.pdf");
    }
}
