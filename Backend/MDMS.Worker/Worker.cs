using System.Text;
using System.Text.Json;
using MDMS.Application.Interfaces;
using MDMS.Application.Settings;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace MDMS.Worker;

public sealed class Worker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqSettings _settings;
    private readonly ILogger<Worker> _logger;
    private readonly object _channelLock = new();
    private IConnection? _connection;
    private IModel? _channel;

    public Worker(
        IServiceScopeFactory scopeFactory,
        IOptions<RabbitMqSettings> settings,
        ILogger<Worker> logger)
    {
        _scopeFactory = scopeFactory;
        _settings = settings.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_settings.Enabled)
        {
            _logger.LogInformation("RabbitMQ consumer is disabled by configuration.");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                ConnectAndConsume(stoppingToken);
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Unable to connect to RabbitMQ at {Host}:{Port}. Retrying in 5 seconds...",
                    _settings.Host,
                    _settings.Port);
                CleanupConnection();
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    private void ConnectAndConsume(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _settings.Host,
            Port = _settings.Port,
            UserName = _settings.Username,
            Password = _settings.Password,
            VirtualHost = _settings.VirtualHost,
            DispatchConsumersAsync = true,
            ConsumerDispatchConcurrency = 15,
            AutomaticRecoveryEnabled = true
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        _channel.ExchangeDeclare(_settings.ExchangeName, ExchangeType.Direct, durable: true, autoDelete: false);
        _channel.QueueDeclare(_settings.QueueName, durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind(_settings.QueueName, _settings.ExchangeName, _settings.RoutingKey);
        _channel.BasicQos(prefetchSize: 0, prefetchCount: 15, global: false);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += async (_, ea) =>
        {
            if (stoppingToken.IsCancellationRequested)
            {
                lock (_channelLock) { _channel.BasicNack(ea.DeliveryTag, multiple: false, requeue: true); }
                return;
            }

            try
            {
                var json = Encoding.UTF8.GetString(ea.Body.ToArray());
                var message = JsonSerializer.Deserialize<MeterCommandMessage>(json);
                if (message is null)
                {
                    _logger.LogWarning("Received invalid/null MeterCommandMessage payload; discarding.");
                    lock (_channelLock) { _channel.BasicAck(ea.DeliveryTag, multiple: false); }
                    return;
                }

                using var scope = _scopeFactory.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<MeterCommandProcessor>();
                var shouldAck = await processor.ProcessAsync(message, stoppingToken);

                if (shouldAck)
                {
                    lock (_channelLock) { _channel.BasicAck(ea.DeliveryTag, multiple: false); }
                }
                else
                {
                    await Task.Delay(300, stoppingToken);
                    lock (_channelLock) { _channel.BasicNack(ea.DeliveryTag, multiple: false, requeue: true); }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled error processing RabbitMQ delivery {DeliveryTag}.", ea.DeliveryTag);
                lock (_channelLock) { _channel.BasicNack(ea.DeliveryTag, multiple: false, requeue: true); }
            }
        };

        _channel.BasicConsume(queue: _settings.QueueName, autoAck: false, consumer: consumer);
        _logger.LogInformation(
            "MDMS.Worker listening on RabbitMQ {Host}:{Port} queue '{Queue}'.",
            _settings.Host,
            _settings.Port,
            _settings.QueueName);
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("MDMS.Worker shutting down gracefully...");
        CleanupConnection();
        return base.StopAsync(cancellationToken);
    }

    private void CleanupConnection()
    {
        try { _channel?.Close(); } catch { }
        try { _channel?.Dispose(); } catch { }
        try { _connection?.Close(); } catch { }
        try { _connection?.Dispose(); } catch { }
        _channel = null;
        _connection = null;
    }
}
