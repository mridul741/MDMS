using MDMS.Frontend.Models;

namespace MDMS.Frontend.Services.ApiClient;

public interface IMdmsApiClient
{
    // End-User
    Task<EndUserDashboardDto?> GetEndUserDashboardAsync(int? customerId = null, CancellationToken ct = default);
    Task<PagedResultDto<BillSummaryDto>?> GetBillsAsync(int? customerId = null, string? status = null, int page = 1, int pageSize = 10, string? search = null, string? sortBy = null, string? sortDir = null, CancellationToken ct = default);
    Task<BillDetailDto?> GetBillByIdAsync(int id, CancellationToken ct = default);
    Task<DownloadedFileDto?> DownloadBillPdfAsync(int billId, CancellationToken ct = default);
    Task<MeterReadingsResponseDto?> GetMeterReadingsAsync(int meterId, string range = "Week", DateTime? startDate = null, DateTime? endDate = null, CancellationToken ct = default);
    Task<IReadOnlyList<NotificationDto>?> GetNotificationsAsync(int? userId = null, bool unreadOnly = false, CancellationToken ct = default);
    Task<UserProfileDto?> GetProfileAsync(int? userId = null, CancellationToken ct = default);

    // Zone Admin
    Task<ZoneDashboardDto?> GetZoneDashboardAsync(int? zoneId = null, CancellationToken ct = default);
    Task<MetersListResponseDto?> GetMetersAsync(string? scope = null, int? zoneId = null, string? search = null, string? status = null, int page = 1, int pageSize = 10, string? sortBy = null, string? sortDir = null, CancellationToken ct = default);
    Task<MeterDetailDto?> GetMeterByIdAsync(int id, CancellationToken ct = default);
    Task<PagedResultDto<CustomerListItemDto>?> GetCustomersAsync(int? zoneId = null, string? search = null, int page = 1, int pageSize = 10, string? status = null, string? sortBy = null, string? sortDir = null, CancellationToken ct = default);
    Task<CustomerDetailDto?> GetCustomerByIdAsync(int id, CancellationToken ct = default);
    Task<PagedResultDto<AlertDto>?> GetAlertsAsync(string? scope = null, int? zoneId = null, string? severity = null, string? status = null, int page = 1, int pageSize = 20, string? search = null, string? sortBy = null, string? sortDir = null, CancellationToken ct = default);
    Task<ZoneSettingDto?> GetZoneSettingsAsync(int? zoneId = null, CancellationToken ct = default);

    // Enterprise Admin
    Task<EnterpriseDashboardDto?> GetEnterpriseDashboardAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ZoneSummaryDto>?> GetZonesAsync(string? search = null, string? status = null, string? sortBy = null, string? sortDir = null, CancellationToken ct = default);
    Task<ZoneDetailDto?> GetZoneByIdAsync(int id, CancellationToken ct = default);
    Task<EnterpriseUsersResponseDto?> GetUsersAsync(int? year = null, string? search = null, string? role = null, string? status = null, string? sortBy = null, string? sortDir = null, CancellationToken ct = default);
    Task<PagedResultDto<AuditLogDto>?> GetAuditLogsAsync(string? user = null, string? status = null, DateTime? fromDate = null, DateTime? toDate = null, int page = 1, int pageSize = 20, string? sortBy = null, string? sortDir = null, CancellationToken ct = default);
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

    // P3 CSV Import/Export, Bulk Deactivate & Reports
    Task<ApiWriteResult<CsvImportPreviewDto>> PreviewCustomersCsvAsync(Stream fileStream, string fileName, CancellationToken ct = default);
    Task<ApiWriteResult<CsvImportCommitResultDto>> CommitCustomersCsvAsync(int importJobId, CancellationToken ct = default);
    Task<ApiWriteResult<CsvImportPreviewDto>> PreviewMetersCsvAsync(Stream fileStream, string fileName, CancellationToken ct = default);
    Task<ApiWriteResult<CsvImportCommitResultDto>> CommitMetersCsvAsync(int importJobId, CancellationToken ct = default);

    Task<ApiWriteResult<BulkDeactivateResponseDto>> BulkDeactivateMetersAsync(IReadOnlyList<int> ids, CancellationToken ct = default);
    Task<ApiWriteResult<BulkDeactivateResponseDto>> BulkDeactivateCustomersAsync(IReadOnlyList<int> ids, CancellationToken ct = default);

    Task<DownloadedFileDto?> ExportMetersCsvAsync(int? zoneId = null, string? search = null, string? status = null, CancellationToken ct = default);
    Task<DownloadedFileDto?> ExportCustomersCsvAsync(int? zoneId = null, string? search = null, string? status = null, CancellationToken ct = default);
    Task<DownloadedFileDto?> ExportAuditLogsReportAsync(string format = "pdf", string? user = null, string? status = null, DateTime? fromDate = null, DateTime? toDate = null, CancellationToken ct = default);
    Task<ConsumptionReportDto?> GetConsumptionReportAsync(int? zoneId = null, int? meterId = null, string range = "Month", DateTime? startDate = null, DateTime? endDate = null, CancellationToken ct = default);

    // P4 Enterprise Map & Persisted Notifications
    Task<IReadOnlyList<ZoneMapMarkerDto>?> GetZoneMapAsync(CancellationToken ct = default);
    Task<NotificationsFeedDto?> GetNotificationFeedAsync(bool unreadOnly = false, CancellationToken ct = default);
    Task<ApiWriteResult> MarkNotificationReadAsync(int id, CancellationToken ct = default);
    Task<ApiWriteResult> MarkAllNotificationsReadAsync(CancellationToken ct = default);

    // Phase 3 Bulk Meter Commands
    Task<ApiWriteResult<BulkCommandSummaryDto>> SubmitBulkMeterCommandAsync(IReadOnlyList<int> meterIds, string commandType, CancellationToken ct = default);
    Task<BulkCommandSummaryDto?> GetBulkCommandSummaryAsync(int requestId, CancellationToken ct = default);
    Task<IReadOnlyList<MeterCommandItemDto>?> GetBulkCommandItemsAsync(int requestId, CancellationToken ct = default);

    // Phase 3 Fixed-Tariff Billing
    Task<ApiWriteResult<GeneratedBillDto>> GenerateBillAsync(int meterId, DateTime billingMonth, CancellationToken ct = default);

    // Phase 3 Dummy Payments
    Task<ApiWriteResult<MockPaymentResponseDto>> ProcessMockPaymentAsync(int billId, string methodLabel, bool simulateFailure = false, CancellationToken ct = default);
    Task<DownloadedFileDto?> DownloadPaymentReceiptPdfAsync(int billId, int? transactionId = null, CancellationToken ct = default);

    // Razorpay Test Mode
    Task<ApiWriteResult<CreateRazorpayOrderResponseDto>> CreateRazorpayOrderAsync(int billId, CancellationToken ct = default);
    Task<ApiWriteResult<MockPaymentResponseDto>> VerifyRazorpayPaymentAsync(int billId, string razorpayOrderId, string razorpayPaymentId, string razorpaySignature, CancellationToken ct = default);
}
