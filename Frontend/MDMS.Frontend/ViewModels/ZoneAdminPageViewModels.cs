
using System.Text.Json.Serialization;

namespace MDMS.Frontend.ViewModels;

public sealed class PagedResultViewModel<T>
{
    [JsonPropertyName("items")]
    public List<T> Items { get; set; } = new();

    [JsonPropertyName("totalCount")]
    public int TotalCount { get; set; }

    [JsonPropertyName("page")]
    public int Page { get; set; }

    [JsonPropertyName("pageSize")]
    public int PageSize { get; set; }

    [JsonPropertyName("totalPages")]
    public int TotalPages { get; set; }
}

public sealed class ChartPointViewModel
{
    [JsonPropertyName("label")]
    public string Label { get; set; } = "";

    [JsonPropertyName("value")]
    public decimal Value { get; set; }
}

public sealed class ZoneDashboardViewModel
{
    [JsonPropertyName("zoneId")]
    public int ZoneId { get; set; }

    [JsonPropertyName("zoneName")]
    public string ZoneName { get; set; } = "";

    [JsonPropertyName("activeMetersCount")]
    public int ActiveMetersCount { get; set; }

    [JsonPropertyName("totalMetersCount")]
    public int TotalMetersCount { get; set; }

    [JsonPropertyName("currentMonthAvgUsageKwh")]
    public decimal CurrentMonthAvgUsageKwh { get; set; }

    [JsonPropertyName("overallAvgUsageKwh")]
    public decimal OverallAvgUsageKwh { get; set; }

    [JsonPropertyName("pendingAlertsCount")]
    public int PendingAlertsCount { get; set; }

    [JsonPropertyName("weekSeries")]
    public List<ChartPointViewModel> WeekSeries { get; set; } = new();

    [JsonPropertyName("monthSeries")]
    public List<ChartPointViewModel> MonthSeries { get; set; } = new();
}

public sealed class MeterListItemViewModel
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("meterNumber")]
    public string MeterNumber { get; set; } = "";

    [JsonPropertyName("ownerId")]
    public int OwnerId { get; set; }

    [JsonPropertyName("ownerName")]
    public string OwnerName { get; set; } = "";

    [JsonPropertyName("zoneId")]
    public int ZoneId { get; set; }

    [JsonPropertyName("zoneName")]
    public string ZoneName { get; set; } = "";

    [JsonPropertyName("status")]
    public string Status { get; set; } = "";

    [JsonPropertyName("lastReading")]
    public decimal LastReading { get; set; }

    [JsonPropertyName("tariffCategory")]
    public string TariffCategory { get; set; } = "";
}

public sealed class MetersListResponseViewModel
{
    [JsonPropertyName("meters")]
    public PagedResultViewModel<MeterListItemViewModel> Meters { get; set; } = new();

    [JsonPropertyName("consumptionByZone")]
    public List<ChartPointViewModel> ConsumptionByZone { get; set; } = new();
}

public sealed class MeterDetailViewModel
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("meterNumber")]
    public string MeterNumber { get; set; } = "";

    [JsonPropertyName("ownerId")]
    public int OwnerId { get; set; }

    [JsonPropertyName("ownerName")]
    public string OwnerName { get; set; } = "";

    [JsonPropertyName("zoneId")]
    public int ZoneId { get; set; }

    [JsonPropertyName("zoneName")]
    public string ZoneName { get; set; } = "";

    [JsonPropertyName("address")]
    public string Address { get; set; } = "";

    [JsonPropertyName("status")]
    public string Status { get; set; } = "";

    [JsonPropertyName("installedDate")]
    public DateTime InstalledDate { get; set; }

    [JsonPropertyName("tariffCategory")]
    public string TariffCategory { get; set; } = "";

    [JsonPropertyName("lastReading")]
    public decimal LastReading { get; set; }

    [JsonPropertyName("usageSeries")]
    public List<ChartPointViewModel> UsageSeries { get; set; } = new();

    [JsonPropertyName("recentReadings")]
    public List<MeterReadingViewModel> RecentReadings { get; set; } = new();
}

public sealed class CustomerListItemViewModel
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("email")]
    public string Email { get; set; } = "";

    [JsonPropertyName("phone")]
    public string Phone { get; set; } = "";

    [JsonPropertyName("meterCount")]
    public int MeterCount { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "";
}

public sealed class CustomerDetailViewModel
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("email")]
    public string Email { get; set; } = "";

    [JsonPropertyName("phone")]
    public string Phone { get; set; } = "";

    [JsonPropertyName("zoneId")]
    public int? ZoneId { get; set; }

    [JsonPropertyName("zoneName")]
    public string ZoneName { get; set; } = "";

    [JsonPropertyName("status")]
    public string Status { get; set; } = "";

    [JsonPropertyName("meters")]
    public List<MeterListItemViewModel> Meters { get; set; } = new();
}

public sealed class AlertViewModel
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("zoneId")]
    public int ZoneId { get; set; }

    [JsonPropertyName("zoneName")]
    public string ZoneName { get; set; } = "";

    [JsonPropertyName("meterId")]
    public int? MeterId { get; set; }

    [JsonPropertyName("meterNumber")]
    public string? MeterNumber { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = "";

    [JsonPropertyName("message")]
    public string Message { get; set; } = "";

    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    [JsonPropertyName("severity")]
    public string Severity { get; set; } = "";

    [JsonPropertyName("status")]
    public string Status { get; set; } = "";

    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; }
}

public sealed class ZoneSettingViewModel
{
    [JsonPropertyName("zoneId")]
    public int ZoneId { get; set; }

    [JsonPropertyName("zoneName")]
    public string ZoneName { get; set; } = "";

    [JsonPropertyName("highConsumptionThreshold")]
    public decimal HighConsumptionThreshold { get; set; }

    [JsonPropertyName("lowConsumptionThreshold")]
    public decimal LowConsumptionThreshold { get; set; }

    [JsonPropertyName("abnormalReadingFrequencyHours")]
    public int AbnormalReadingFrequencyHours { get; set; }

    [JsonPropertyName("inactiveMeterDurationDays")]
    public int InactiveMeterDurationDays { get; set; }

    [JsonPropertyName("emailEnabled")]
    public bool EmailEnabled { get; set; }

    [JsonPropertyName("smsEnabled")]
    public bool SmsEnabled { get; set; }
}

public sealed class ZoneReportsViewModel
{
    public ZoneDashboardViewModel Dashboard { get; set; } = new();

    public int TotalCustomers { get; set; }

    public int TotalMeters { get; set; }

    public List<ChartPointViewModel> ConsumptionByZone { get; set; } = new();
}
