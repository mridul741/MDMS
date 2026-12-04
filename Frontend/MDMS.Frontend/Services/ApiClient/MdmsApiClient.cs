using System.Net;
using System.Net.Http.Json;
using System.Text;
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
        CancellationToken ct = default)
        => GetOrDefaultAsync<PagedResultDto<BillSummaryDto>>(
            BuildUrl("api/bills",
                ("customerId", customerId?.ToString()),
                ("status", status),
                ("page", page.ToString()),
                ("pageSize", pageSize.ToString())),
            ct);

    public Task<BillDetailDto?> GetBillByIdAsync(int id, CancellationToken ct = default)
        => GetOrDefaultAsync<BillDetailDto>($"api/bills/{id}", ct);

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

    private sealed record NotificationsFeedDto(int UnreadCount, IReadOnlyList<NotificationDto> Items);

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
        CancellationToken ct = default)
        => GetOrDefaultAsync<MetersListResponseDto>(
            BuildUrl("api/meters",
                ("scope", scope),
                ("zoneId", zoneId?.ToString()),
                ("search", search),
                ("status", status),
                ("page", page.ToString()),
                ("pageSize", pageSize.ToString())),
            ct);

    public Task<MeterDetailDto?> GetMeterByIdAsync(int id, CancellationToken ct = default)
        => GetOrDefaultAsync<MeterDetailDto>($"api/meters/{id}", ct);

    public Task<PagedResultDto<CustomerListItemDto>?> GetCustomersAsync(
        int? zoneId = null,
        string? search = null,
        int page = 1,
        int pageSize = 10,
        CancellationToken ct = default)
        => GetOrDefaultAsync<PagedResultDto<CustomerListItemDto>>(
            BuildUrl("api/customers",
                ("zoneId", zoneId?.ToString()),
                ("search", search),
                ("page", page.ToString()),
                ("pageSize", pageSize.ToString())),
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
        CancellationToken ct = default)
        => GetOrDefaultAsync<PagedResultDto<AlertDto>>(
            BuildUrl("api/alerts",
                ("scope", scope),
                ("zoneId", zoneId?.ToString()),
                ("severity", severity),
                ("status", status),
                ("page", page.ToString()),
                ("pageSize", pageSize.ToString())),
            ct);

    public Task<ZoneSettingDto?> GetZoneSettingsAsync(int? zoneId = null, CancellationToken ct = default)
        => GetOrDefaultAsync<ZoneSettingDto>(BuildUrl("api/settings/zone", ("zoneId", zoneId?.ToString())), ct);

    public Task<EnterpriseDashboardDto?> GetEnterpriseDashboardAsync(CancellationToken ct = default)
        => GetOrDefaultAsync<EnterpriseDashboardDto>("api/dashboard/enterprise", ct);

    public Task<IReadOnlyList<ZoneSummaryDto>?> GetZonesAsync(CancellationToken ct = default)
        => GetOrDefaultAsync<IReadOnlyList<ZoneSummaryDto>>("api/zones", ct);

    public Task<ZoneDetailDto?> GetZoneByIdAsync(int id, CancellationToken ct = default)
        => GetOrDefaultAsync<ZoneDetailDto>($"api/zones/{id}", ct);

    public Task<EnterpriseUsersResponseDto?> GetUsersAsync(int? year = null, CancellationToken ct = default)
        => GetOrDefaultAsync<EnterpriseUsersResponseDto>(BuildUrl("api/users", ("year", year?.ToString())), ct);

    public Task<PagedResultDto<AuditLogDto>?> GetAuditLogsAsync(
        string? user = null,
        string? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
        => GetOrDefaultAsync<PagedResultDto<AuditLogDto>>(
            BuildUrl("api/audit-logs",
                ("user", user),
                ("status", status),
                ("fromDate", fromDate?.ToString("yyyy-MM-dd")),
                ("toDate", toDate?.ToString("yyyy-MM-dd")),
                ("page", page.ToString()),
                ("pageSize", pageSize.ToString())),
            ct);

    public Task<EnterpriseSettingDto?> GetEnterpriseSettingsAsync(CancellationToken ct = default)
        => GetOrDefaultAsync<EnterpriseSettingDto>("api/settings/enterprise", ct);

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
