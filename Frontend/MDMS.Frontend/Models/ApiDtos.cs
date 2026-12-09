namespace MDMS.Frontend.Models;

public sealed record ChartPointDto(string Label, decimal Value);

public sealed record PagedResultDto<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
}

public sealed record EndUserDashboardDto(
    int CustomerId,
    string CustomerName,
    DateTime TodayDateUtc,
    string ZoneName,
    DateTime LastSyncedUtc,
    int SourceMeterId,
    string SourceMeterNumber,
    decimal CurrentConsumptionKwh,
    decimal CurrentMonthBillAmount,
    DateTime? CurrentMonthDueDate,
    decimal OutstandingBalance,
    decimal? LastPaymentAmount,
    DateTime? LastPaymentDate,
    IReadOnlyList<ChartPointDto> DaySeries,
    IReadOnlyList<ChartPointDto> WeekSeries,
    IReadOnlyList<ChartPointDto> MonthSeries,
    IReadOnlyList<ChartPointDto> YearSeries);

public sealed record BillSummaryDto(
    int Id,
    int MeterId,
    string MeterNumber,
    DateTime BillingMonth,
    decimal TotalAmount,
    DateTime DueDate,
    string Status,
    DateTime? PaidOnDate,
    decimal? ConsumptionKwh = null);

public sealed record BillDayDto(
    DateTime Date,
    decimal Reading,
    decimal ConsumptionKwh,
    decimal Cost);

public sealed record PaymentTransactionDto(
    int Id,
    int BillId,
    string ReferenceNumber,
    decimal Amount,
    string MethodLabel,
    string Status,
    string? FailureReason,
    DateTime CreatedAtUtc);

public sealed record MockPaymentResponseDto(
    int TransactionId,
    int BillId,
    string ReferenceNumber,
    decimal Amount,
    string MethodLabel,
    string Status,
    string? FailureReason,
    string BillStatus,
    DateTime CreatedAtUtc);

public sealed record CreateRazorpayOrderResponseDto(
    string OrderId,
    int AmountPaise,
    string Currency,
    string KeyId,
    int BillId,
    string BillNumber,
    string CustomerName,
    string CustomerEmail);

public sealed record BillDetailDto(
    int Id,
    int CustomerId,
    string CustomerName,
    string ZoneName,
    int MeterId,
    string MeterNumber,
    DateTime BillingMonth,
    decimal TotalAmount,
    DateTime DueDate,
    string Status,
    DateTime? PaidOnDate,
    IReadOnlyList<BillDayDto> Days,
    IReadOnlyList<PaymentTransactionDto>? Payments = null);

public sealed record MeterReadingRowDto(
    DateTime Timestamp,
    decimal ReadingValue,
    decimal Difference,
    string Notes);

public sealed record MeterReadingsResponseDto(
    int MeterId,
    string MeterNumber,
    string Range,
    DateTime StartDate,
    DateTime EndDate,
    IReadOnlyList<ChartPointDto> CurrentPeriodSeries,
    IReadOnlyList<ChartPointDto> PreviousPeriodSeries,
    IReadOnlyList<MeterReadingRowDto> Readings);

public sealed record NotificationDto(
    int Id,
    string Category,
    string Title,
    string Message,
    bool IsRead,
    DateTime Timestamp);

public sealed record UserProfileDto(
    int UserId,
    string Name,
    string Email,
    string Phone,
    string Role,
    string? ZoneName,
    bool EmailNotificationsEnabled,
    bool SmsNotificationsEnabled);

public sealed record ZoneDashboardDto(
    int ZoneId,
    string ZoneName,
    int ActiveMetersCount,
    int TotalMetersCount,
    decimal CurrentMonthAvgUsageKwh,
    decimal OverallAvgUsageKwh,
    int PendingAlertsCount,
    IReadOnlyList<ChartPointDto> WeekSeries,
    IReadOnlyList<ChartPointDto> MonthSeries);

public sealed record MeterListItemDto(
    int Id,
    string MeterNumber,
    int OwnerId,
    string OwnerName,
    int ZoneId,
    string ZoneName,
    string Status,
    decimal LastReading,
    string TariffCategory);

public sealed record MetersListResponseDto(
    PagedResultDto<MeterListItemDto> Meters,
    IReadOnlyList<ChartPointDto> ConsumptionByZone);

public sealed record MeterDetailDto(
    int Id,
    string MeterNumber,
    int OwnerId,
    string OwnerName,
    int ZoneId,
    string ZoneName,
    string Address,
    string Status,
    DateTime InstalledDate,
    string TariffCategory,
    decimal LastReading,
    IReadOnlyList<ChartPointDto> UsageSeries,
    IReadOnlyList<MeterReadingRowDto> RecentReadings);

public sealed record CustomerListItemDto(
    int Id,
    string Name,
    string Email,
    string Phone,
    int MeterCount,
    string Status);

public sealed record CustomerDetailDto(
    int Id,
    string Name,
    string Email,
    string Phone,
    int? ZoneId,
    string ZoneName,
    string Status,
    IReadOnlyList<MeterListItemDto> Meters);

public sealed record AlertDto(
    int Id,
    int ZoneId,
    string ZoneName,
    int? MeterId,
    string? MeterNumber,
    string Title,
    string Message,
    string Type,
    string Severity,
    string Status,
    DateTime Timestamp,
    decimal? ConsumptionKwh = null,
    decimal? ThresholdKwh = null);

public sealed record ZoneSettingDto(
    int ZoneId,
    string ZoneName,
    decimal HighConsumptionThreshold,
    decimal LowConsumptionThreshold,
    int AbnormalReadingFrequencyHours,
    int InactiveMeterDurationDays,
    bool EmailEnabled,
    bool SmsEnabled);

public sealed record EnterpriseDashboardDto(
    int TotalZones,
    int TotalMeters,
    int CriticalAlertsCount,
    IReadOnlyList<ChartPointDto> AvgConsumptionPerZone,
    IReadOnlyList<AlertDto> RecentCriticalAlerts);

public sealed record ZoneSummaryDto(
    int Id,
    string Code,
    string Name,
    string Location,
    string Pincode,
    string Description,
    int? AssignedAdminId,
    string AssignedAdminName,
    int TotalMeters,
    string Status);

public sealed record EnterpriseUserItemDto(
    int Id,
    string Name,
    string Email,
    string Role,
    int? ZoneId,
    string ZoneName,
    string Status);

public sealed record ZoneDetailDto(
    ZoneSummaryDto Summary,
    IReadOnlyList<MeterListItemDto> Meters,
    IReadOnlyList<EnterpriseUserItemDto> Users);

public sealed record EnterpriseUsersResponseDto(
    IReadOnlyList<EnterpriseUserItemDto> Admins,
    IReadOnlyList<EnterpriseUserItemDto> Consumers,
    int ActiveCount,
    int DeactivatedCount,
    int SelectedYear);

public sealed record AuditLogDto(
    int Id,
    string LogCode,
    DateTime Timestamp,
    int? UserId,
    string UserName,
    string Action,
    string Resource,
    string Status);

public sealed record EnterpriseSettingDto(
    int DataRetentionDays,
    int AutoLogoutMinutes,
    int AuditLogRetentionDays,
    string TimeZone,
    string DefaultLanguage,
    string Currency,
    bool DefaultEmailNotifications,
    bool DefaultSmsNotifications);
