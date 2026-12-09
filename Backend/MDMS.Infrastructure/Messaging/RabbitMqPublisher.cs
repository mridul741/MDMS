using System.Text;
using System.Text.Json;
using MDMS.Application.Interfaces;
using MDMS.Application.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace MDMS.Infrastructure.Messaging;

public sealed class RabbitMqPublisher : IRabbitMqPublisher, IDisposable
{
    private readonly RabbitMqSettings _settings;
    private readonly ILogger<RabbitMqPublisher> _logger;
    private readonly object _lock = new();
    private IConnection? _connection;
    private IModel? _channel;
    private bool _topologyDeclared;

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
            var json = JsonSerializer.Serialize(message);
            var body = Encoding.UTF8.GetBytes(json);

            lock (_lock)
            {
                var channel = EnsureChannel();
                var props = channel.CreateBasicProperties();
                props.Persistent = true;
                props.ContentType = "application/json";

                channel.BasicPublish(
                    exchange: _settings.ExchangeName,
                    routingKey: _settings.RoutingKey,
                    basicProperties: props,
                    body: body);
            }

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
            ResetChannel();
            return Task.FromResult(false);
        }
    }

    private IModel EnsureChannel()
    {
        if (_connection is not { IsOpen: true })
        {
            _channel?.Dispose();
            _connection?.Dispose();
            _topologyDeclared = false;

            var factory = new ConnectionFactory
            {
                HostName = _settings.Host,
                Port = _settings.Port,
                UserName = _settings.Username,
                Password = _settings.Password,
                VirtualHost = _settings.VirtualHost,
                RequestedConnectionTimeout = TimeSpan.FromSeconds(3),
                AutomaticRecoveryEnabled = true
            };

            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();
        }
        else if (_channel is not { IsOpen: true })
        {
            _channel?.Dispose();
            _topologyDeclared = false;
            _channel = _connection.CreateModel();
        }

        if (!_topologyDeclared)
        {
            _channel.ExchangeDeclare(_settings.ExchangeName, ExchangeType.Direct, durable: true, autoDelete: false);
            _channel.QueueDeclare(_settings.QueueName, durable: true, exclusive: false, autoDelete: false);
            _channel.QueueBind(_settings.QueueName, _settings.ExchangeName, _settings.RoutingKey);
            _topologyDeclared = true;
        }

        return _channel;
    }

    private void ResetChannel()
    {
        lock (_lock)
        {
            _topologyDeclared = false;
            try { _channel?.Dispose(); } catch { }
            try { _connection?.Dispose(); } catch { }
            _channel = null;
            _connection = null;
        }
    }

    public void Dispose() => ResetChannel();
}
