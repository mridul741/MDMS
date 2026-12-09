using MDMS.Application.DTOs.Bills;
using MDMS.Application.DTOs.Operations;

namespace MDMS.Application.Interfaces;

public interface IMockPaymentService
{
    Task<MockPaymentResponseDto> ProcessMockPaymentAsync(
        int billId,
        MockPaymentRequestDto request,
        CurrentUserContext actor,
        CancellationToken ct = default);

    Task<FileExportResultDto> GeneratePaymentReceiptPdfAsync(
        int billId,
        int? transactionId,
        CurrentUserContext actor,
        CancellationToken ct = default);
}
