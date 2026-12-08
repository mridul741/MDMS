using MDMS.Application.DTOs.Bills;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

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
}
