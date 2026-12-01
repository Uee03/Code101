using System.Text;
using RabbitMQ.Client;

namespace Code101.Kit;

// Publishes outbox rows to the topic exchange. The channel has publisher confirms with tracking on: BasicPublishAsync does not
// return until the broker has taken responsibility for the message, and throws when it nacks or returns it. Only then does the
// relay mark the row as published. That is the "at least once" half of the guarantee.
public sealed class RabbitPublisher(RabbitConnection rabbit) : IAsyncDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IChannel? _channel;

    public async Task PublishAsync(OutboxMessage message, CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            var channel = await ChannelAsync(ct);
            var headers = new Dictionary<string, object?> { ["schema"] = 1 };
            if (message.TraceParent is not null)
            {
                headers["traceparent"] = message.TraceParent;
            }
            var properties = new BasicProperties
            {
                Persistent = true,
                MessageId = message.MessageId.ToString(),
                Type = message.Type,
                ContentType = "application/json",
                CorrelationId = message.CorrelationId,
                Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds()),
                Headers = headers,
            };
            await channel.BasicPublishAsync(
                exchange: rabbit.Options.Exchange,
                routingKey: message.Type,
                mandatory: false,
                basicProperties: properties,
                body: Encoding.UTF8.GetBytes(message.Payload),
                cancellationToken: ct);
        }
        catch
        {
            // A channel that failed is not trusted again: the next attempt opens a new one.
            if (_channel is not null)
            {
                await _channel.DisposeAsync();
                _channel = null;
            }
            throw;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<IChannel> ChannelAsync(CancellationToken ct)
    {
        if (_channel is not null)
        {
            return _channel;
        }
        var connection = await rabbit.GetAsync(ct);
        var options = new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true);
        var channel = await connection.CreateChannelAsync(options, ct);
        await channel.ExchangeDeclareAsync(exchange: rabbit.Options.Exchange, type: ExchangeType.Topic, durable: true, cancellationToken: ct);
        _channel = channel;
        return channel;
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
        {
            await _channel.DisposeAsync();
        }
        _gate.Dispose();
    }
}
