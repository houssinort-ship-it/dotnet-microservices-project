using MassTransit;

namespace OrdersAPI.Messaging;

/// <summary>RabbitMQ connection settings bound from the <c>RabbitMq</c> configuration section.</summary>
public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string Host { get; set; } = "localhost";

    public ushort Port { get; set; } = 5672;

    public string VirtualHost { get; set; } = "/";

    public string Username { get; set; } = "guest";

    public string Password { get; set; } = "guest";
}

public static class RabbitMqBusExtensions
{
    /// <summary>Registers the RabbitMQ transport using the values from configuration.</summary>
    public static IBusRegistrationConfigurator AddRabbitMqTransport(
        this IBusRegistrationConfigurator configurator,
        RabbitMqOptions options)
    {
        configurator.UsingRabbitMq((context, cfg) =>
        {
            cfg.Host(options.Host, options.Port, options.VirtualHost, host =>
            {
                host.Username(options.Username);
                host.Password(options.Password);
            });

            // Transient database failures are retried before the message is dead-lettered.
            cfg.UseMessageRetry(retry => retry.Immediate(3));

            // Endpoint names are derived from consumer type names (kebab-case),
            // so this service subscribes on the "product-created" queue.
            cfg.ConfigureEndpoints(context);
        });

        return configurator;
    }
}
