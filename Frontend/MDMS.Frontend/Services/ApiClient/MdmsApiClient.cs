using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using MDMS.Frontend.Models;

namespace MDMS.Frontend.Services.ApiClient;

public sealed class MdmsApiClient : IMdmsApiClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<MdmsApiClient> _logger;

    public MdmsApiClient(HttpClient httpClient, ILogger<MdmsApiClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public Task<EndUserDashboardDto?> GetEndUserDashboardAsync(int? customerId = null, CancellationToken ct = default)
        => GetOrDefaultAsync<EndUserDashboardDto>(BuildUrl("api/dashboard/end-user", ("customerId", customerId?.ToString())), ct);

    public Task<PagedResultDto<BillSummaryDto>?> GetBillsAsync(
        int? customerId = null,
        string? status = null,
        int page = 1,
        int pageSize = 10,
        string? search = null,
        string? sortBy = null,
        string? sortDir = null,
        CancellationToken ct = default)
        => GetOrDefaultAsync<PagedResultDto<BillSummaryDto>>(
            BuildUrl("api/bills",
                ("customerId", customerId?.ToString()),
                ("status", status),
                ("page", page.ToString()),
                ("pageSize", pageSize.ToString()),
                ("search", search),
                ("sortBy", sortBy),
                ("sortDir", sortDir)),
            ct);

    public Task<BillDetailDto?> GetBillByIdAsync(int id, CancellationToken ct = default)
        => GetOrDefaultAsync<BillDetailDto>($"api/bills/{id}", ct);

    public Task<DownloadedFileDto?> DownloadBillPdfAsync(int billId, CancellationToken ct = default)
        => DownloadFileAsync($"api/bills/{billId}/pdf", ct);

    public Task<MeterReadingsResponseDto?> GetMeterReadingsAsync(
        int meterId,
        string range = "Week",
        DateTime? startDate = null,
        DateTime? endDate = null,
        CancellationToken ct = default)
        => GetOrDefaultAsync<MeterReadingsResponseDto>(
            BuildUrl($"api/meters/{meterId}/readings",
                ("range", range),
                ("startDate", startDate?.ToString("O")),
                ("endDate", endDate?.ToString("O"))),
            ct);

    public async Task<IReadOnlyList<NotificationDto>?> GetNotificationsAsync(
        int? userId = null,
        bool unreadOnly = false,
        CancellationToken ct = default)
    {
        var feed = await GetOrDefaultAsync<NotificationsFeedDto>(
            BuildUrl("api/notifications",
                ("unreadOnly", unreadOnly ? "true" : "false")),
            ct);
        return feed?.Items ?? Array.Empty<NotificationDto>();
    }

    public Task<UserProfileDto?> GetProfileAsync(int? userId = null, CancellationToken ct = default)
        => GetOrDefaultAsync<UserProfileDto>(BuildUrl("api/settings/profile", ("userId", userId?.ToString())), ct);

    public Task<ZoneDashboardDto?> GetZoneDashboardAsync(int? zoneId = null, CancellationToken ct = default)
        => GetOrDefaultAsync<ZoneDashboardDto>(BuildUrl("api/dashboard/zone", ("zoneId", zoneId?.ToString())), ct);

    public Task<MetersListResponseDto?> GetMetersAsync(
        string? scope = null,
        int? zoneId = null,
        string? search = null,
        string? status = null,
        int page = 1,
        int pageSize = 10,
        string? sortBy = null,
        string? sortDir = null,
        CancellationToken ct = default)
        => GetOrDefaultAsync<MetersListResponseDto>(
            BuildUrl("api/meters",
                ("scope", scope),
                ("zoneId", zoneId?.ToString()),
                ("search", search),
                ("status", status),
                ("page", page.ToString()),
                ("pageSize", pageSize.ToString()),
                ("sortBy", sortBy),
                ("sortDir", sortDir)),
            ct);

    public Task<MeterDetailDto?> GetMeterByIdAsync(int id, CancellationToken ct = default)
        => GetOrDefaultAsync<MeterDetailDto>($"api/meters/{id}", ct);

    public Task<PagedResultDto<CustomerListItemDto>?> GetCustomersAsync(
        int? zoneId = null,
        string? search = null,
        int page = 1,
        int pageSize = 10,
        string? status = null,
        string? sortBy = null,
        string? sortDir = null,
        CancellationToken ct = default)
        => GetOrDefaultAsync<PagedResultDto<CustomerListItemDto>>(
            BuildUrl("api/customers",
                ("zoneId", zoneId?.ToString()),
                ("search", search),
                ("page", page.ToString()),
                ("pageSize", pageSize.ToString()),
                ("status", status),
                ("sortBy", sortBy),
                ("sortDir", sortDir)),
            ct);

    public Task<CustomerDetailDto?> GetCustomerByIdAsync(int id, CancellationToken ct = default)
        => GetOrDefaultAsync<CustomerDetailDto>($"api/customers/{id}", ct);

    public Task<PagedResultDto<AlertDto>?> GetAlertsAsync(
        string? scope = null,
        int? zoneId = null,
        string? severity = null,
        string? status = null,
        int page = 1,
        int pageSize = 20,
        string? search = null,
        string? sortBy = null,
        string? sortDir = null,
        CancellationToken ct = default)
        => GetOrDefaultAsync<PagedResultDto<AlertDto>>(
            BuildUrl("api/alerts",
                ("scope", scope),
                ("zoneId", zoneId?.ToString()),
                ("severity", severity),
                ("status", status),
                ("page", page.ToString()),
                ("pageSize", pageSize.ToString()),
                ("search", search),
                ("sortBy", sortBy),
                ("sortDir", sortDir)),
            ct);

    public Task<ZoneSettingDto?> GetZoneSettingsAsync(int? zoneId = null, CancellationToken ct = default)
        => GetOrDefaultAsync<ZoneSettingDto>(BuildUrl("api/settings/zone", ("zoneId", zoneId?.ToString())), ct);

    public Task<EnterpriseDashboardDto?> GetEnterpriseDashboardAsync(CancellationToken ct = default)
        => GetOrDefaultAsync<EnterpriseDashboardDto>("api/dashboard/enterprise", ct);

    public Task<IReadOnlyList<ZoneSummaryDto>?> GetZonesAsync(
        string? search = null,
        string? status = null,
        string? sortBy = null,
        string? sortDir = null,
        CancellationToken ct = default)
        => GetOrDefaultAsync<IReadOnlyList<ZoneSummaryDto>>(
            BuildUrl("api/zones",
                ("search", search),
                ("status", status),
                ("sortBy", sortBy),
                ("sortDir", sortDir)),
            ct);

    public Task<ZoneDetailDto?> GetZoneByIdAsync(int id, CancellationToken ct = default)
        => GetOrDefaultAsync<ZoneDetailDto>($"api/zones/{id}", ct);

    public Task<EnterpriseUsersResponseDto?> GetUsersAsync(
        int? year = null,
        string? search = null,
        string? role = null,
        string? status = null,
        string? sortBy = null,
        string? sortDir = null,
        CancellationToken ct = default)
        => GetOrDefaultAsync<EnterpriseUsersResponseDto>(
            BuildUrl("api/users",
                ("year", year?.ToString()),
                ("search", search),
                ("role", role),
                ("status", status),
                ("sortBy", sortBy),
                ("sortDir", sortDir)),
            ct);

    public Task<PagedResultDto<AuditLogDto>?> GetAuditLogsAsync(
        string? user = null,
        string? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int page = 1,
        int pageSize = 20,
        string? sortBy = null,
        string? sortDir = null,
        CancellationToken ct = default)
        => GetOrDefaultAsync<PagedResultDto<AuditLogDto>>(
            BuildUrl("api/audit-logs",
                ("user", user),
                ("status", status),
                ("fromDate", fromDate?.ToString("yyyy-MM-dd")),
                ("toDate", toDate?.ToString("yyyy-MM-dd")),
                ("page", page.ToString()),
                ("pageSize", pageSize.ToString()),
                ("sortBy", sortBy),
                ("sortDir", sortDir)),
            ct);

    public Task<EnterpriseSettingDto?> GetEnterpriseSettingsAsync(CancellationToken ct = default)
        => GetOrDefaultAsync<EnterpriseSettingDto>("api/settings/enterprise", ct);

    public Task<ApiWriteResult<ZoneSummaryDto>> CreateZoneAsync(CreateZoneModel model, CancellationToken ct = default)
        => SendWriteAsync<ZoneSummaryDto>(HttpMethod.Post, "api/zones", model, ct);

    public Task<ApiWriteResult<ZoneSummaryDto>> UpdateZoneAsync(int id, UpdateZoneModel model, CancellationToken ct = default)
        => SendWriteAsync<ZoneSummaryDto>(HttpMethod.Put, $"api/zones/{id}", model, ct);

    public Task<ApiWriteResult<StatusChangeResponseDto>> UpdateZoneStatusAsync(int id, string status, CancellationToken ct = default)
        => SendWriteAsync<StatusChangeResponseDto>(HttpMethod.Patch, $"api/zones/{id}/status", new { status }, ct);

    public Task<ApiWriteResult<EnterpriseUserItemDto>> UpdateUserAsync(int id, UpdateUserModel model, CancellationToken ct = default)
        => SendWriteAsync<EnterpriseUserItemDto>(HttpMethod.Put, $"api/users/{id}", model, ct);

    public Task<ApiWriteResult<StatusChangeResponseDto>> UpdateUserStatusAsync(int id, string status, CancellationToken ct = default)
        => SendWriteAsync<StatusChangeResponseDto>(HttpMethod.Patch, $"api/users/{id}/status", new { status }, ct);

    public Task<ApiWriteResult<MeterListItemDto>> CreateMeterAsync(CreateMeterModel model, CancellationToken ct = default)
        => SendWriteAsync<MeterListItemDto>(HttpMethod.Post, "api/meters", model, ct);

    public Task<ApiWriteResult<MeterListItemDto>> UpdateMeterAsync(int id, UpdateMeterModel model, CancellationToken ct = default)
        => SendWriteAsync<MeterListItemDto>(HttpMethod.Put, $"api/meters/{id}", model, ct);

    public Task<ApiWriteResult<StatusChangeResponseDto>> UpdateMeterStatusAsync(int id, string status, CancellationToken ct = default)
        => SendWriteAsync<StatusChangeResponseDto>(HttpMethod.Patch, $"api/meters/{id}/status", new { status }, ct);

    public Task<ApiWriteResult<CustomerListItemDto>> CreateCustomerAsync(CreateCustomerModel model, CancellationToken ct = default)
        => SendWriteAsync<CustomerListItemDto>(HttpMethod.Post, "api/customers", model, ct);

    public Task<ApiWriteResult<CustomerListItemDto>> UpdateCustomerAsync(int id, UpdateCustomerModel model, CancellationToken ct = default)
        => SendWriteAsync<CustomerListItemDto>(HttpMethod.Put, $"api/customers/{id}", model, ct);

    public Task<ApiWriteResult<StatusChangeResponseDto>> UpdateCustomerStatusAsync(int id, string status, CancellationToken ct = default)
        => SendWriteAsync<StatusChangeResponseDto>(HttpMethod.Patch, $"api/customers/{id}/status", new { status }, ct);

    public Task<ApiWriteResult<EnterpriseSettingDto>> UpdateEnterpriseSettingsAsync(UpdateEnterpriseSettingModel model, CancellationToken ct = default)
        => SendWriteAsync<EnterpriseSettingDto>(HttpMethod.Put, "api/settings/enterprise", model, ct);

    public Task<ApiWriteResult<ZoneSettingDto>> UpdateZoneSettingsAsync(UpdateZoneSettingModel model, CancellationToken ct = default)
        => SendWriteAsync<ZoneSettingDto>(HttpMethod.Put, "api/settings/zone", model, ct);

    public Task<ApiWriteResult<UserProfileDto>> UpdateProfileAsync(UpdateProfileModel model, CancellationToken ct = default)
        => SendWriteAsync<UserProfileDto>(HttpMethod.Put, "api/settings/profile", model, ct);

    public Task<ApiWriteResult<CsvImportPreviewDto>> PreviewCustomersCsvAsync(Stream fileStream, string fileName, CancellationToken ct = default)
        => UploadCsvPreviewAsync("api/imports/customers/preview", fileStream, fileName, ct);

    public Task<ApiWriteResult<CsvImportCommitResultDto>> CommitCustomersCsvAsync(int importJobId, CancellationToken ct = default)
        => SendWriteAsync<CsvImportCommitResultDto>(HttpMethod.Post, $"api/imports/customers/commit?importJobId={importJobId}", new { }, ct);

    public Task<ApiWriteResult<CsvImportPreviewDto>> PreviewMetersCsvAsync(Stream fileStream, string fileName, CancellationToken ct = default)
        => UploadCsvPreviewAsync("api/imports/meters/preview", fileStream, fileName, ct);

    public Task<ApiWriteResult<CsvImportCommitResultDto>> CommitMetersCsvAsync(int importJobId, CancellationToken ct = default)
        => SendWriteAsync<CsvImportCommitResultDto>(HttpMethod.Post, $"api/imports/meters/commit?importJobId={importJobId}", new { }, ct);

    public Task<ApiWriteResult<BulkDeactivateResponseDto>> BulkDeactivateMetersAsync(IReadOnlyList<int> ids, CancellationToken ct = default)
        => SendWriteAsync<BulkDeactivateResponseDto>(HttpMethod.Post, "api/meters/bulk-deactivate", new { ids }, ct);

    public Task<ApiWriteResult<BulkDeactivateResponseDto>> BulkDeactivateCustomersAsync(IReadOnlyList<int> ids, CancellationToken ct = default)
        => SendWriteAsync<BulkDeactivateResponseDto>(HttpMethod.Post, "api/customers/bulk-deactivate", new { ids }, ct);

    public Task<DownloadedFileDto?> ExportMetersCsvAsync(int? zoneId = null, string? search = null, string? status = null, CancellationToken ct = default)
        => DownloadFileAsync(BuildUrl("api/exports/meters", ("zoneId", zoneId?.ToString()), ("search", search), ("status", status)), ct);

    public Task<DownloadedFileDto?> ExportCustomersCsvAsync(int? zoneId = null, string? search = null, string? status = null, CancellationToken ct = default)
        => DownloadFileAsync(BuildUrl("api/exports/customers", ("zoneId", zoneId?.ToString()), ("search", search), ("status", status)), ct);

    public Task<DownloadedFileDto?> ExportAuditLogsReportAsync(string format = "pdf", string? user = null, string? status = null, DateTime? fromDate = null, DateTime? toDate = null, CancellationToken ct = default)
        => DownloadFileAsync(BuildUrl("api/reports/audit-logs", ("format", format), ("user", user), ("status", status), ("fromDate", fromDate?.ToString("yyyy-MM-dd")), ("toDate", toDate?.ToString("yyyy-MM-dd"))), ct);

    public Task<ConsumptionReportDto?> GetConsumptionReportAsync(int? zoneId = null, int? meterId = null, string range = "Month", DateTime? startDate = null, DateTime? endDate = null, CancellationToken ct = default)
        => GetOrDefaultAsync<ConsumptionReportDto>(BuildUrl("api/reports/consumption", ("zoneId", zoneId?.ToString()), ("meterId", meterId?.ToString()), ("range", range), ("startDate", startDate?.ToString("yyyy-MM-dd")), ("endDate", endDate?.ToString("yyyy-MM-dd"))), ct);

    public Task<IReadOnlyList<ZoneMapMarkerDto>?> GetZoneMapAsync(CancellationToken ct = default)
        => GetOrDefaultAsync<IReadOnlyList<ZoneMapMarkerDto>>("api/zones/map", ct);

    public Task<NotificationsFeedDto?> GetNotificationFeedAsync(bool unreadOnly = false, CancellationToken ct = default)
        => GetOrDefaultAsync<NotificationsFeedDto>(BuildUrl("api/notifications", ("unreadOnly", unreadOnly ? "true" : "false")), ct);

    public async Task<ApiWriteResult> MarkNotificationReadAsync(int id, CancellationToken ct = default)
    {
        var outcome = await SendWriteAsync<object>(HttpMethod.Patch, $"api/notifications/{id}/read", new { }, ct);
        return new ApiWriteResult(outcome.Success, outcome.ErrorMessage, outcome.ValidationErrors);
    }

    public async Task<ApiWriteResult> MarkAllNotificationsReadAsync(CancellationToken ct = default)
    {
        var outcome = await SendWriteAsync<object>(HttpMethod.Post, "api/notifications/read-all", new { }, ct);
        return new ApiWriteResult(outcome.Success, outcome.ErrorMessage, outcome.ValidationErrors);
    }

    public Task<ApiWriteResult<BulkCommandSummaryDto>> SubmitBulkMeterCommandAsync(
        IReadOnlyList<int> meterIds,
        string commandType,
        CancellationToken ct = default)
        => SendWriteAsync<BulkCommandSummaryDto>(
            HttpMethod.Post,
            "api/meter-commands/bulk",
            new { meterIds, commandType },
            ct);

    public Task<BulkCommandSummaryDto?> GetBulkCommandSummaryAsync(int requestId, CancellationToken ct = default)
        => GetOrDefaultAsync<BulkCommandSummaryDto>($"api/meter-commands/{requestId}", ct);

    public Task<IReadOnlyList<MeterCommandItemDto>?> GetBulkCommandItemsAsync(int requestId, CancellationToken ct = default)
        => GetOrDefaultAsync<IReadOnlyList<MeterCommandItemDto>>($"api/meter-commands/{requestId}/commands", ct);

    public Task<ApiWriteResult<GeneratedBillDto>> GenerateBillAsync(
        int meterId,
        DateTime billingMonth,
        CancellationToken ct = default)
        => SendWriteAsync<GeneratedBillDto>(
            HttpMethod.Post,
            "api/billing/generate",
            new { meterId, billingMonth },
            ct);

    public Task<ApiWriteResult<MockPaymentResponseDto>> ProcessMockPaymentAsync(
        int billId,
        string methodLabel,
        bool simulateFailure = false,
        CancellationToken ct = default)
        => SendWriteAsync<MockPaymentResponseDto>(
            HttpMethod.Post,
            $"api/bills/{billId}/payments/mock",
            new { methodLabel, simulateFailure },
            ct);

    public Task<DownloadedFileDto?> DownloadPaymentReceiptPdfAsync(
        int billId,
        int? transactionId = null,
        CancellationToken ct = default)
        => DownloadFileAsync(
            BuildUrl($"api/bills/{billId}/payments/receipt", ("transactionId", transactionId?.ToString())),
            ct);

    public Task<ApiWriteResult<CreateRazorpayOrderResponseDto>> CreateRazorpayOrderAsync(
        int billId,
        CancellationToken ct = default)
        => SendWriteAsync<CreateRazorpayOrderResponseDto>(
            HttpMethod.Post,
            $"api/bills/{billId}/payments/razorpay/order",
            new { },
            ct);

    public Task<ApiWriteResult<MockPaymentResponseDto>> VerifyRazorpayPaymentAsync(
        int billId,
        string razorpayOrderId,
        string razorpayPaymentId,
        string razorpaySignature,
        CancellationToken ct = default)
        => SendWriteAsync<MockPaymentResponseDto>(
            HttpMethod.Post,
            $"api/bills/{billId}/payments/razorpay/verify",
            new { razorpayOrderId, razorpayPaymentId, razorpaySignature },
            ct);

    private async Task<ApiWriteResult<CsvImportPreviewDto>> UploadCsvPreviewAsync(
        string relativeUrl,
        Stream fileStream,
        string fileName,
        CancellationToken ct)
    {
        try
        {
            using var content = new MultipartFormDataContent();
            using var streamContent = new StreamContent(fileStream);
            content.Add(streamContent, "file", fileName);
            using var response = await _httpClient.PostAsync(relativeUrl, content, ct);
            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<CsvImportPreviewDto>(cancellationToken: ct);
                return new ApiWriteResult<CsvImportPreviewDto>(true, data);
            }

            var (message, errors) = await ParseProblemDetailsAsync(response, ct);
            return new ApiWriteResult<CsvImportPreviewDto>(false, null, message, errors);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Backend API CSV upload failed for {Url}", relativeUrl);
            return new ApiWriteResult<CsvImportPreviewDto>(false, null, "Unable to connect to MDMS.API.");
        }
    }

    private async Task<DownloadedFileDto?> DownloadFileAsync(string relativeUrl, CancellationToken ct)
    {
        using var response = await _httpClient.GetAsync(relativeUrl, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var bytes = await response.Content.ReadAsByteArrayAsync(ct);
        var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
        var fileName = response.Content.Headers.ContentDisposition?.FileNameStar
            ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"')
            ?? "export.bin";
        return new DownloadedFileDto(bytes, contentType, fileName);
    }

    private async Task<ApiWriteResult<T>> SendWriteAsync<T>(
        HttpMethod method,
        string relativeUrl,
        object payload,
        CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, relativeUrl)
            {
                Content = JsonContent.Create(payload)
            };
            using var response = await _httpClient.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct);
                return new ApiWriteResult<T>(true, data);
            }

            var (message, errors) = await ParseProblemDetailsAsync(response, ct);
            return new ApiWriteResult<T>(false, default, message, errors);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Backend API request failed for {Method} {Url}", method, relativeUrl);
            return new ApiWriteResult<T>(false, default, "Unable to connect to MDMS.API. Ensure the Backend API is running.");
        }
    }

    private static async Task<(string Message, IReadOnlyDictionary<string, string[]>? Errors)> ParseProblemDetailsAsync(
        HttpResponseMessage response,
        CancellationToken ct)
    {
        var fallback = $"Request failed with status {(int)response.StatusCode}.";
        try
        {
            var raw = await response.Content.ReadAsStringAsync(ct);
            if (string.IsNullOrWhiteSpace(raw))
            {
                return (fallback, null);
            }

            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;

            string? detail = root.TryGetProperty("detail", out var detailProp) ? detailProp.GetString() : null;
            string? title = root.TryGetProperty("title", out var titleProp) ? titleProp.GetString() : null;
            string? message = !string.IsNullOrWhiteSpace(detail) ? detail : title;

            Dictionary<string, string[]>? errors = null;
            if (root.TryGetProperty("errors", out var errorsProp) && errorsProp.ValueKind == JsonValueKind.Object)
            {
                errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
                foreach (var prop in errorsProp.EnumerateObject())
                {
                    if (prop.Value.ValueKind == JsonValueKind.Array)
                    {
                        var msgs = prop.Value.EnumerateArray()
                            .Select(x => x.GetString())
                            .Where(x => !string.IsNullOrWhiteSpace(x))
                            .Cast<string>()
                            .ToArray();
                        if (msgs.Length > 0)
                        {
                            errors[prop.Name] = msgs;
                        }
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(message) && errors is { Count: > 0 })
            {
                message = string.Join(" ", errors.Values.SelectMany(v => v));
            }

            return (message ?? fallback, errors);
        }
        catch
        {
            return (fallback, null);
        }
    }

    private async Task<T?> GetOrDefaultAsync<T>(string relativeUrl, CancellationToken ct)
    {
        using var response = await _httpClient.GetAsync(relativeUrl, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            _logger.LogWarning("Backend API returned 404 for {Url}", relativeUrl);
            return default;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct);
    }

    private static string BuildUrl(string path, params (string Key, string? Value)[] queryParams)
    {
        var sb = new StringBuilder(path);
        var hasQuery = false;

        foreach (var (key, value) in queryParams)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            sb.Append(hasQuery ? '&' : '?');
            sb.Append(Uri.EscapeDataString(key));
            sb.Append('=');
            sb.Append(Uri.EscapeDataString(value));
            hasQuery = true;
        }

        return sb.ToString();
    }
}
