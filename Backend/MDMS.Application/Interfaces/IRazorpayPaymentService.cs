using MDMS.Application.DTOs.Bills;

namespace MDMS.Application.Interfaces;

public interface IRazorpayPaymentService
{
    Task<CreateRazorpayOrderResponseDto> CreateOrderAsync(
        int billId,
        CurrentUserContext actor,
        CancellationToken ct = default);

    Task<MockPaymentResponseDto> VerifyAndRecordPaymentAsync(
        int billId,
        VerifyRazorpayPaymentRequestDto request,
        CurrentUserContext actor,
        CancellationToken ct = default);
}
