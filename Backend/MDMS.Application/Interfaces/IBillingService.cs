using MDMS.Application.DTOs.Bills;
using MDMS.Application.DTOs.Common;

namespace MDMS.Application.Interfaces;

public interface IBillingService
{
    Task<GeneratedBillDto> GenerateBillAsync(
        GenerateBillRequestDto request,
        CurrentUserContext actor,
        CancellationToken ct = default);

    Task<PagedResultDto<BillSummaryDto>> GetScopedBillsAsync(
        CurrentUserContext actor,
        int? zoneId = null,
        int? customerId = null,
        string? status = null,
        int page = 1,
        int pageSize = 10,
        string? search = null,
        string? sortBy = null,
        string? sortDir = null,
        CancellationToken ct = default);
}
