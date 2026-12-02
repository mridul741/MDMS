using System.Text.Json.Serialization;

namespace MDMS.Frontend.ViewModels;

public sealed class EnterpriseDashboardViewModel
{
    [JsonPropertyName("totalZones")]
    public int TotalZones { get; set; }

    [JsonPropertyName("totalMeters")]
    public int TotalMeters { get; set; }

    [JsonPropertyName("criticalAlertsCount")]
    public int CriticalAlertsCount { get; set; }

    [JsonPropertyName("avgConsumptionPerZone")]
    public List<EnterpriseChartPointViewModel> AvgConsumptionPerZone { get; set; } = new();

    [JsonPropertyName("recentCriticalAlerts")]
    public List<EnterpriseAlertViewModel> RecentCriticalAlerts { get; set; } = new();
}

public sealed class EnterpriseChartPointViewModel
{
    [JsonPropertyName("label")]
    public string Label { get; set; } = string.Empty;

    [JsonPropertyName("value")]
    public decimal Value { get; set; }
}

public sealed class EnterpriseZoneSummaryViewModel
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("location")]
    public string Location { get; set; } = string.Empty;

    [JsonPropertyName("pincode")]
    public string Pincode { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("assignedAdminId")]
    public int? AssignedAdminId { get; set; }

    [JsonPropertyName("assignedAdminName")]
    public string AssignedAdminName { get; set; } = string.Empty;

    [JsonPropertyName("totalMeters")]
    public int TotalMeters { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;
}

public sealed class EnterpriseUserViewModel
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;

    [JsonPropertyName("role")]
    public string Role { get; set; } = string.Empty;

    [JsonPropertyName("zoneId")]
    public int? ZoneId { get; set; }

    [JsonPropertyName("zoneName")]
    public string ZoneName { get; set; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;
}

public sealed class EnterpriseZoneDetailViewModel
{
    [JsonPropertyName("summary")]
    public EnterpriseZoneSummaryViewModel Summary { get; set; } = new();

    [JsonPropertyName("meters")]
    public List<EnterpriseMeterViewModel> Meters { get; set; } = new();

    [JsonPropertyName("users")]
    public List<EnterpriseUserViewModel> Users { get; set; } = new();
}

public sealed class EnterpriseMeterViewModel
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("meterNumber")]
    public string MeterNumber { get; set; } = string.Empty;

    [JsonPropertyName("ownerId")]
    public int OwnerId { get; set; }

    [JsonPropertyName("ownerName")]
    public string OwnerName { get; set; } = string.Empty;

    [JsonPropertyName("zoneId")]
    public int ZoneId { get; set; }

    [JsonPropertyName("zoneName")]
    public string ZoneName { get; set; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("lastReading")]
    public decimal LastReading { get; set; }

    [JsonPropertyName("tariffCategory")]
    public string TariffCategory { get; set; } = string.Empty;
}

public sealed class EnterpriseUsersResponseViewModel
{
    [JsonPropertyName("admins")]
    public List<EnterpriseUserViewModel> Admins { get; set; } = new();

    [JsonPropertyName("consumers")]
    public List<EnterpriseUserViewModel> Consumers { get; set; } = new();

    [JsonPropertyName("activeCount")]
    public int ActiveCount { get; set; }

    [JsonPropertyName("deactivatedCount")]
    public int DeactivatedCount { get; set; }

    [JsonPropertyName("selectedYear")]
    public int SelectedYear { get; set; }

    public List<EnterpriseUserViewModel> AllUsers =>
        Admins.Concat(Consumers).ToList();
}

public sealed class EnterpriseAuditLogViewModel
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("logCode")]
    public string LogCode { get; set; } = string.Empty;

    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; }

    [JsonPropertyName("userId")]
    public int? UserId { get; set; }

    [JsonPropertyName("userName")]
    public string UserName { get; set; } = string.Empty;

    [JsonPropertyName("action")]
    public string Action { get; set; } = string.Empty;

    [JsonPropertyName("resource")]
    public string Resource { get; set; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;
}

public sealed class EnterpriseAuditLogsResponseViewModel
{
    [JsonPropertyName("items")]
    public List<EnterpriseAuditLogViewModel> Items { get; set; } = new();

    [JsonPropertyName("totalCount")]
    public int TotalCount { get; set; }

    [JsonPropertyName("page")]
    public int Page { get; set; }

    [JsonPropertyName("pageSize")]
    public int PageSize { get; set; }
}

public sealed class EnterpriseSettingsViewModel
{
    [JsonPropertyName("dataRetentionDays")]
    public int DataRetentionDays { get; set; }

    [JsonPropertyName("autoLogoutMinutes")]
    public int AutoLogoutMinutes { get; set; }

    [JsonPropertyName("auditLogRetentionDays")]
    public int AuditLogRetentionDays { get; set; }

    [JsonPropertyName("timeZone")]
    public string TimeZone { get; set; } = string.Empty;

    [JsonPropertyName("defaultLanguage")]
    public string DefaultLanguage { get; set; } = string.Empty;

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = string.Empty;

    [JsonPropertyName("defaultEmailNotifications")]
    public bool DefaultEmailNotifications { get; set; }

    [JsonPropertyName("defaultSmsNotifications")]
    public bool DefaultSmsNotifications { get; set; }
}

public sealed class EnterpriseReportsViewModel
{
    public EnterpriseDashboardViewModel Dashboard { get; set; } = new();

    public List<EnterpriseZoneSummaryViewModel> Zones { get; set; } = new();
}

public sealed class EnterpriseMetersResponseViewModel
{
    [JsonPropertyName("meters")]
    public EnterpriseMeterPagedResultViewModel Meters { get; set; } = new();
}

public sealed class EnterpriseMeterPagedResultViewModel
{
    [JsonPropertyName("items")]
    public List<EnterpriseMeterViewModel> Items { get; set; } = new();

    [JsonPropertyName("totalCount")]
    public int TotalCount { get; set; }

    [JsonPropertyName("page")]
    public int Page { get; set; }

    [JsonPropertyName("pageSize")]
    public int PageSize { get; set; }
}

public sealed class EnterpriseAlertViewModel
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("zoneId")]
    public int ZoneId { get; set; }

    [JsonPropertyName("zoneName")]
    public string ZoneName { get; set; } = string.Empty;

    [JsonPropertyName("meterId")]
    public int? MeterId { get; set; }

    [JsonPropertyName("meterNumber")]
    public string? MeterNumber { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("severity")]
    public string Severity { get; set; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; }
}

public sealed class EnterpriseAlertsResponseViewModel
{
    [JsonPropertyName("items")]
    public List<EnterpriseAlertViewModel> Items { get; set; } = new();

    [JsonPropertyName("totalCount")]
    public int TotalCount { get; set; }

    [JsonPropertyName("page")]
    public int Page { get; set; }

    [JsonPropertyName("pageSize")]
    public int PageSize { get; set; }
}
