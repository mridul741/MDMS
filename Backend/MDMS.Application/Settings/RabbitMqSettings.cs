namespace MDMS.Application.Settings;

public sealed class RabbitMqSettings
{
    public const string SectionName = "RabbitMq";

    public bool Enabled { get; set; } = true;
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string Username { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";
    public string ExchangeName { get; set; } = "mdms.commands.exchange";
    public string QueueName { get; set; } = "mdms.meter.commands";
    public string RoutingKey { get; set; } = "meter.command";
    public int MaxRetryAttempts { get; set; } = 3;
}
