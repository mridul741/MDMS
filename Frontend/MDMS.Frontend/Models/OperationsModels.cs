namespace MDMS.Frontend.Models;

public sealed record CsvPreviewRowDto(
    int RowNumber,
    Dictionary<string, string> Fields,
    bool IsValid,
    string? ErrorMessage);

public sealed record CsvImportPreviewDto(
    int ImportJobId,
    string JobType,
    string FileName,
    int TotalRows,
    int ValidRows,
    int InvalidRows,
    IReadOnlyList<CsvPreviewRowDto> Rows);

public sealed record CsvImportCommitResultDto(
    int ImportJobId,
    int CommittedCount,
    string Message);

public sealed record BulkOutcomeItemDto(
    int Id,
    string Identifier,
    bool Success,
    string Message);

public sealed record BulkDeactivateResponseDto(
    int RequestedCount,
    int SucceededCount,
    int FailedCount,
    IReadOnlyList<BulkOutcomeItemDto> Outcomes);

public sealed record ConsumptionReportRowDto(
    string Label,
    decimal ConsumptionKwh,
    int MeterCount);

public sealed record ConsumptionReportDto(
    string Scope,
    string Range,
    DateTime StartDate,
    DateTime EndDate,
    decimal TotalConsumptionKwh,
    IReadOnlyList<ChartPointDto> Series,
    IReadOnlyList<ConsumptionReportRowDto> Rows);

public sealed record DownloadedFileDto(
    byte[] Content,
    string ContentType,
    string FileName);

public sealed record ZoneMapMarkerDto(
    int Id,
    string Code,
    string Name,
    string Location,
    double? Latitude,
    double? Longitude,
    int CustomerCount,
    decimal MonthlyConsumptionKwh,
    int CriticalAlertCount,
    string Status);

public sealed record NotificationsFeedDto(
    int UnreadCount,
    IReadOnlyList<NotificationDto> Items);

public sealed record BulkCommandSummaryDto(
    int RequestId,
    string CommandType,
    string Status,
    int TotalCommands,
    int PendingCount,
    int QueuedCount,
    int ProcessingCount,
    int SucceededCount,
    int FailedCount,
    DateTime CreatedAtUtc,
    DateTime? CompletedAtUtc);

public sealed record MeterCommandItemDto(
    int Id,
    int BulkCommandRequestId,
    int MeterId,
    string MeterNumber,
    string ZoneName,
    string CommandType,
    string Status,
    int AttemptCount,
    string? ResultMessage,
    decimal? ReadingValue,
    DateTime CreatedAtUtc,
    DateTime? ProcessedAtUtc);

public sealed record BulkCommandStatusViewModel(
    BulkCommandSummaryDto Summary,
    IReadOnlyList<MeterCommandItemDto> Commands,
    string BackController);

public sealed record GeneratedBillDto(
    int Id,
    int MeterId,
    string MeterNumber,
    int CustomerId,
    string CustomerName,
    DateTime BillingMonth,
    decimal OpeningReading,
    decimal ClosingReading,
    decimal ConsumptionKwh,
    decimal TariffPerKwh,
    decimal TotalAmount,
    DateTime DueDate,
    string Status);
