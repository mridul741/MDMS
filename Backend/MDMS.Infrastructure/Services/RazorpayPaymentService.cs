using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MDMS.Application.DTOs.Bills;
using MDMS.Application.Interfaces;
using MDMS.Application.Settings;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MDMS.Infrastructure.Services;

public sealed class RazorpayPaymentService : IRazorpayPaymentService
{
    private readonly MdmsDbContext _db;
    private readonly RazorpaySettings _settings;

    public RazorpayPaymentService(MdmsDbContext db, IOptions<RazorpaySettings> settings)
    {
        _db = db;
        _settings = settings.Value;
    }

    public async Task<CreateRazorpayOrderResponseDto> CreateOrderAsync(
        int billId,
        CurrentUserContext actor,
        CancellationToken ct = default)
    {
        EnsureConfigured();

        var bill = await _db.Bills
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.Meter)
            .FirstOrDefaultAsync(b => b.Id == billId, ct)
            ?? throw new KeyNotFoundException($"Bill {billId} was not found.");

        if (bill.CustomerId != actor.DomainUserId)
        {
            throw new UnauthorizedAccessException("Only the bill owner can pay this bill.");
        }

        var alreadyPaid = bill.Status == BillStatus.Paid || await _db.PaymentTransactions
            .AsNoTracking()
            .AnyAsync(p => p.BillId == bill.Id && p.Status == PaymentTransactionStatus.Succeeded, ct);

        if (alreadyPaid)
        {
            throw new InvalidOperationException($"Bill #{bill.Id} is already paid.");
        }

        var amountPaise = Math.Max(100, (int)Math.Round(bill.TotalAmount * 100m, MidpointRounding.AwayFromZero));
        var currency = string.IsNullOrWhiteSpace(_settings.Currency) ? "INR" : _settings.Currency.Trim().ToUpperInvariant();
        var billNumber = $"BILL-{bill.Id:D4}";

        using var http = new HttpClient
        {
            BaseAddress = new Uri("https://api.razorpay.com/v1/"),
            Timeout = TimeSpan.FromSeconds(15)
        };
        var basicToken = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{_settings.KeyId}:{_settings.KeySecret}"));
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", basicToken);

        var payload = new
        {
            amount = amountPaise,
            currency,
            receipt = billNumber,
            notes = new
            {
                billId = bill.Id.ToString(),
                meterNumber = bill.Meter.MeterNumber
            }
        };

        using var response = await http.PostAsJsonAsync("orders", payload, ct);
        var raw = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
        {
            throw new ArgumentException($"Razorpay order creation failed ({(int)response.StatusCode}): {raw}");
        }

        using var doc = JsonDocument.Parse(raw);
        var orderId = doc.RootElement.GetProperty("id").GetString()
            ?? throw new InvalidOperationException("Razorpay did not return an order ID.");

        return new CreateRazorpayOrderResponseDto(
            orderId,
            amountPaise,
            currency,
            _settings.KeyId,
            bill.Id,
            billNumber,
            bill.Customer.Name,
            bill.Customer.Email);
    }

    public async Task<MockPaymentResponseDto> VerifyAndRecordPaymentAsync(
        int billId,
        VerifyRazorpayPaymentRequestDto request,
        CurrentUserContext actor,
        CancellationToken ct = default)
    {
        EnsureConfigured();

        var bill = await _db.Bills
            .Include(b => b.Meter)
            .FirstOrDefaultAsync(b => b.Id == billId, ct)
            ?? throw new KeyNotFoundException($"Bill {billId} was not found.");

        if (bill.CustomerId != actor.DomainUserId)
        {
            throw new UnauthorizedAccessException("Only the bill owner can pay this bill.");
        }

        var alreadyPaid = bill.Status == BillStatus.Paid || await _db.PaymentTransactions
            .AsNoTracking()
            .AnyAsync(p => p.BillId == bill.Id && p.Status == PaymentTransactionStatus.Succeeded, ct);

        if (alreadyPaid)
        {
            throw new InvalidOperationException($"Bill #{bill.Id} is already paid.");
        }

        var expectedBytes = ComputeHmacSha256(
            $"{request.RazorpayOrderId}|{request.RazorpayPaymentId}",
            _settings.KeySecret);
        var actualHex = request.RazorpaySignature.Trim().ToLowerInvariant();
        var expectedHex = Convert.ToHexString(expectedBytes).ToLowerInvariant();
        var isValid = CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(actualHex),
            Encoding.ASCII.GetBytes(expectedHex));

        var now = DateTime.UtcNow;
        var status = isValid ? PaymentTransactionStatus.Succeeded : PaymentTransactionStatus.Failed;
        var failureReason = isValid ? null : "Invalid Razorpay payment signature.";

        var txn = new PaymentTransaction
        {
            BillId = bill.Id,
            CustomerId = bill.CustomerId,
            ReferenceNumber = request.RazorpayPaymentId,
            Amount = bill.TotalAmount,
            MethodLabel = "Razorpay",
            Status = status,
            FailureReason = failureReason,
            CreatedAtUtc = now
        };

        _db.PaymentTransactions.Add(txn);

        if (isValid)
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
            LogCode = $"RZP-{now:yyyyMMddHHmmssfff}-{Random.Shared.Next(1000, 9999)}",
            UserId = actor.DomainUserId,
            UserName = actorName,
            Action = "Razorpay Bill Payment",
            Resource = $"Bill #{bill.Id} ({bill.Meter.MeterNumber}) Ref {request.RazorpayPaymentId} -> {status}",
            Timestamp = now,
            Status = isValid ? AuditStatus.Success : AuditStatus.Failed
        });

        await _db.SaveChangesAsync(ct);

        if (!isValid)
        {
            throw new ArgumentException("Razorpay payment signature verification failed.");
        }

        return new MockPaymentResponseDto(
            txn.Id,
            bill.Id,
            txn.ReferenceNumber,
            txn.Amount,
            txn.MethodLabel,
            txn.Status.ToString(),
            txn.FailureReason,
            bill.Status.ToString(),
            txn.CreatedAtUtc);
    }

    private void EnsureConfigured()
    {
        if (string.IsNullOrWhiteSpace(_settings.KeyId) || string.IsNullOrWhiteSpace(_settings.KeySecret))
        {
            throw new ArgumentException(
                "Razorpay KeyId and KeySecret are not configured. Set Razorpay:KeyId and Razorpay:KeySecret via User Secrets or environment variables.");
        }
    }

    private static byte[] ComputeHmacSha256(string data, string secret)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
    }
}
