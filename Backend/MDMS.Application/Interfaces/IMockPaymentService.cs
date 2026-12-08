using MDMS.Application.DTOs.Bills;

namespace MDMS.Application.Interfaces;

public interface IMockPaymentService
{
    Task<MockPaymentResponseDto> ProcessMockPaymentAsync(
        int billId,
        MockPaymentRequestDto request,
        CurrentUserContext actor,
        CancellationToken ct = default);
}
