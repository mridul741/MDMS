using System.Text;
using System.Text.Json;
using MDMS.Application.Interfaces;
using MDMS.Application.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace MDMS.Infrastructure.Messaging;

public sealed class RabbitMqPublisher : IRabbitMqPublisher
{
    private readonly RabbitMqSettings _settings;
    private readonly ILogger<RabbitMqPublisher> _logger;

    public RabbitMqPublisher(IOptions<RabbitMqSettings> settings, ILogger<RabbitMqPublisher> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public Task<bool> PublishMeterCommandAsync(MeterCommandMessage message, CancellationToken ct = default)
    {
        if (!_settings.Enabled)
        {
            return Task.FromResult(false);
        }

        try
        {
            var factory = new ConnectionFactory
            {
                HostName = _settings.Host,
                Port = _settings.Port,
                UserName = _settings.Username,
                Password = _settings.Password,
                VirtualHost = _settings.VirtualHost,
                RequestedConnectionTimeout = TimeSpan.FromSeconds(3)
            };

            using var connection = factory.CreateConnection();
            using var channel = connection.CreateModel();

            channel.ExchangeDeclare(_settings.ExchangeName, ExchangeType.Direct, durable: true, autoDelete: false);
            channel.QueueDeclare(_settings.QueueName, durable: true, exclusive: false, autoDelete: false);
            channel.QueueBind(_settings.QueueName, _settings.ExchangeName, _settings.RoutingKey);

            var json = JsonSerializer.Serialize(message);
            var body = Encoding.UTF8.GetBytes(json);

            var props = channel.CreateBasicProperties();
            props.Persistent = true;
            props.ContentType = "application/json";

            channel.BasicPublish(
                exchange: _settings.ExchangeName,
                routingKey: _settings.RoutingKey,
                basicProperties: props,
                body: body);

            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "RabbitMQ publish failed for MeterCommand {MeterCommandId} (Host={Host}:{Port}). Command remains Pending.",
                message.MeterCommandId,
                _settings.Host,
                _settings.Port);
            return Task.FromResult(false);
        }
    }
}
