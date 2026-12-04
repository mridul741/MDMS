using MDMS.Frontend.Models;

namespace MDMS.Frontend.Services.ApiClient;

public interface IMdmsApiClient
{
    // End-User
    Task<EndUserDashboardDto?> GetEndUserDashboardAsync(int? customerId = null, CancellationToken ct = default);
    Task<PagedResultDto<BillSummaryDto>?> GetBillsAsync(int? customerId = null, string? status = null, int page = 1, int pageSize = 10, CancellationToken ct = default);
    Task<BillDetailDto?> GetBillByIdAsync(int id, CancellationToken ct = default);
    Task<MeterReadingsResponseDto?> GetMeterReadingsAsync(int meterId, string range = "Week", DateTime? startDate = null, DateTime? endDate = null, CancellationToken ct = default);
    Task<IReadOnlyList<NotificationDto>?> GetNotificationsAsync(int? userId = null, bool unreadOnly = false, CancellationToken ct = default);
    Task<UserProfileDto?> GetProfileAsync(int? userId = null, CancellationToken ct = default);

    // Zone Admin
    Task<ZoneDashboardDto?> GetZoneDashboardAsync(int? zoneId = null, CancellationToken ct = default);
    Task<MetersListResponseDto?> GetMetersAsync(string? scope = null, int? zoneId = null, string? search = null, string? status = null, int page = 1, int pageSize = 10, CancellationToken ct = default);
    Task<MeterDetailDto?> GetMeterByIdAsync(int id, CancellationToken ct = default);
    Task<PagedResultDto<CustomerListItemDto>?> GetCustomersAsync(int? zoneId = null, string? search = null, int page = 1, int pageSize = 10, CancellationToken ct = default);
    Task<CustomerDetailDto?> GetCustomerByIdAsync(int id, CancellationToken ct = default);
    Task<PagedResultDto<AlertDto>?> GetAlertsAsync(string? scope = null, int? zoneId = null, string? severity = null, string? status = null, int page = 1, int pageSize = 20, CancellationToken ct = default);
    Task<ZoneSettingDto?> GetZoneSettingsAsync(int? zoneId = null, CancellationToken ct = default);

    // Enterprise Admin
    Task<EnterpriseDashboardDto?> GetEnterpriseDashboardAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ZoneSummaryDto>?> GetZonesAsync(CancellationToken ct = default);
    Task<ZoneDetailDto?> GetZoneByIdAsync(int id, CancellationToken ct = default);
    Task<EnterpriseUsersResponseDto?> GetUsersAsync(int? year = null, CancellationToken ct = default);
    Task<PagedResultDto<AuditLogDto>?> GetAuditLogsAsync(string? user = null, string? status = null, DateTime? fromDate = null, DateTime? toDate = null, int page = 1, int pageSize = 20, CancellationToken ct = default);
    Task<EnterpriseSettingDto?> GetEnterpriseSettingsAsync(CancellationToken ct = default);

    // P2 CRUD & Settings Writes
    Task<ApiWriteResult<ZoneSummaryDto>> CreateZoneAsync(CreateZoneModel model, CancellationToken ct = default);
    Task<ApiWriteResult<ZoneSummaryDto>> UpdateZoneAsync(int id, UpdateZoneModel model, CancellationToken ct = default);
    Task<ApiWriteResult<StatusChangeResponseDto>> UpdateZoneStatusAsync(int id, string status, CancellationToken ct = default);

    Task<ApiWriteResult<EnterpriseUserItemDto>> UpdateUserAsync(int id, UpdateUserModel model, CancellationToken ct = default);
    Task<ApiWriteResult<StatusChangeResponseDto>> UpdateUserStatusAsync(int id, string status, CancellationToken ct = default);

    Task<ApiWriteResult<MeterListItemDto>> CreateMeterAsync(CreateMeterModel model, CancellationToken ct = default);
    Task<ApiWriteResult<MeterListItemDto>> UpdateMeterAsync(int id, UpdateMeterModel model, CancellationToken ct = default);
    Task<ApiWriteResult<StatusChangeResponseDto>> UpdateMeterStatusAsync(int id, string status, CancellationToken ct = default);

    Task<ApiWriteResult<CustomerListItemDto>> CreateCustomerAsync(CreateCustomerModel model, CancellationToken ct = default);
    Task<ApiWriteResult<CustomerListItemDto>> UpdateCustomerAsync(int id, UpdateCustomerModel model, CancellationToken ct = default);
    Task<ApiWriteResult<StatusChangeResponseDto>> UpdateCustomerStatusAsync(int id, string status, CancellationToken ct = default);

    Task<ApiWriteResult<EnterpriseSettingDto>> UpdateEnterpriseSettingsAsync(UpdateEnterpriseSettingModel model, CancellationToken ct = default);
    Task<ApiWriteResult<ZoneSettingDto>> UpdateZoneSettingsAsync(UpdateZoneSettingModel model, CancellationToken ct = default);
    Task<ApiWriteResult<UserProfileDto>> UpdateProfileAsync(UpdateProfileModel model, CancellationToken ct = default);
}
