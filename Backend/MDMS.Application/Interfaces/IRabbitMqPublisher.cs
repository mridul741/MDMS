namespace MDMS.Application.Interfaces;

public sealed record MeterCommandMessage(
    int MeterCommandId,
    int BulkCommandRequestId,
    int MeterId,
    string CommandType);

public interface IRabbitMqPublisher
{
    Task<bool> PublishMeterCommandAsync(MeterCommandMessage message, CancellationToken ct = default);
}
