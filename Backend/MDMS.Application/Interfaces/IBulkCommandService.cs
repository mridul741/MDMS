using MDMS.Application.DTOs.MeterCommands;

namespace MDMS.Application.Interfaces;

public interface IBulkCommandService
{
    Task<BulkCommandSummaryDto> CreateBulkCommandAsync(
        BulkMeterCommandRequestDto request,
        CurrentUserContext actor,
        CancellationToken ct = default);

    Task<BulkCommandSummaryDto?> GetBulkCommandSummaryAsync(
        int requestId,
        CurrentUserContext actor,
        CancellationToken ct = default);

    Task<IReadOnlyList<MeterCommandItemDto>?> GetBulkCommandItemsAsync(
        int requestId,
        CurrentUserContext actor,
        CancellationToken ct = default);
}
