using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Code101.Kit;

public sealed class RabbitOptions
{
    public string Host { get; init; } = "rabbitmq";
    public int Port { get; init; } = 5672;
    public string User { get; init; } = "";
    public string Password { get; init; } = "";
    public string Exchange { get; init; } = "tasksteams.events";
    public string DeadLetterExchange { get; init; } = "tasksteams.dlx";

    // The queue this service consumes from, for example "tasks-service.events". Empty for a service that only publishes.
    public string Queue { get; init; } = "";
    public string ClientName { get; init; } = "service";
    public ushort Prefetch { get; init; } = 10;
    public int MaxAttempts { get; init; } = 3;
}

// One long-lived connection per process (connections are expensive, channels are cheap). Automatic recovery is on:
// after a broker restart the client reconnects and restores its channels, queues and consumers by itself.
public sealed class RabbitConnection(IOptions<RabbitOptions> options, ILogger<RabbitConnection> logger) : IAsyncDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IConnection? _connection;

    public RabbitOptions Options => options.Value;

    public async Task<IConnection> GetAsync(CancellationToken ct)
    {
        if (_connection is not null)
        {
            return _connection;
        }
        await _gate.WaitAsync(ct);
        try
        {
            if (_connection is null)
            {
                var o = options.Value;
                var factory = new ConnectionFactory
                {
                    HostName = o.Host,
                    Port = o.Port,
                    UserName = o.User,
                    Password = o.Password,
                    ClientProvidedName = o.ClientName,
                    AutomaticRecoveryEnabled = true,
                    NetworkRecoveryInterval = TimeSpan.FromSeconds(5),
                };
                _connection = await factory.CreateConnectionAsync(ct);
                logger.LogInformation("Connected to the broker at {Host}:{Port} as {Client}", o.Host, o.Port, o.ClientName);
            }
            return _connection;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }
        _gate.Dispose();
    }
}
