using System.Diagnostics;
using System.Text;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Code101.Kit;

public sealed record Incoming(Guid MessageId, string Type, string Payload);

// A service writes one or more handlers; the consumer host calls them. A handler changes its own database through the
// context it receives and never saves or commits: the host does that in the same transaction as the inbox row.
public interface IMessageHandler<TDb> where TDb : ServiceDbContext
{
    // The event types (routing keys) this handler wants. The queue is bound to the union over all handlers.
    IReadOnlyCollection<string> Types { get; }

    Task HandleAsync(TDb db, Incoming message, CancellationToken ct);
}

public sealed class ConsumerStatus
{
    public bool Ready { get; set; }
}

// Ready means: connected, queue declared, consuming. A service that cannot receive is not ready.
public sealed class ConsumerReadinessProbe(ConsumerStatus status) : IReadinessProbe
{
    public string Name => "consumer";

    public Task<bool> CheckAsync(CancellationToken ct) => Task.FromResult(status.Ready);
}

// Declares the queue and its dead-letter queue, then consumes with manual acknowledgements.
// For each message: one transaction inserts the inbox row (a duplicate stops here), runs the handlers, commits; only then the ack.
// A handler that keeps failing is retried a few times with a growing, jittered pause; then the message is rejected without requeue,
// and the broker moves it to the dead-letter queue for a human to look at.
public sealed class ConsumerHost<TDb>(IServiceScopeFactory scopes, RabbitConnection rabbit, ConsumerStatus status,
    ILogger<ConsumerHost<TDb>> logger) : BackgroundService where TDb : ServiceDbContext
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                status.Ready = false;
                logger.LogWarning(ex, "The consumer could not start; it will try again in 5 seconds");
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

    private async Task RunAsync(CancellationToken ct)
    {
        var o = rabbit.Options;
        string[] types;
        await using (var scope = scopes.CreateAsyncScope())
        {
            types = scope.ServiceProvider.GetServices<IMessageHandler<TDb>>().SelectMany(h => h.Types).Distinct().ToArray();
        }

        var connection = await rabbit.GetAsync(ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
        await channel.ExchangeDeclareAsync(exchange: o.Exchange, type: ExchangeType.Topic, durable: true, cancellationToken: ct);
        await channel.ExchangeDeclareAsync(exchange: o.DeadLetterExchange, type: ExchangeType.Direct, durable: true, cancellationToken: ct);
        await channel.QueueDeclareAsync(queue: o.Queue + ".dlq", durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
        await channel.QueueBindAsync(queue: o.Queue + ".dlq", exchange: o.DeadLetterExchange, routingKey: o.Queue, cancellationToken: ct);
        await channel.QueueDeclareAsync(queue: o.Queue, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-dead-letter-exchange"] = o.DeadLetterExchange,
                ["x-dead-letter-routing-key"] = o.Queue,
            }, cancellationToken: ct);
        foreach (var type in types)
        {
            await channel.QueueBindAsync(queue: o.Queue, exchange: o.Exchange, routingKey: type, cancellationToken: ct);
        }
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: o.Prefetch, global: false, cancellationToken: ct);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += (_, delivery) => OnMessageAsync(channel, delivery, ct);
        await channel.BasicConsumeAsync(queue: o.Queue, autoAck: false, consumer: consumer, cancellationToken: ct);
        status.Ready = true;
        logger.LogInformation("Consuming {Queue}, bound to {Types}", o.Queue, string.Join(", ", types));

        // Automatic recovery restores the channel and the consumer after a broker restart; this task only keeps them alive.
        await Task.Delay(Timeout.Infinite, ct);
    }

    private async Task OnMessageAsync(IChannel channel, BasicDeliverEventArgs delivery, CancellationToken ct)
    {
        var properties = delivery.BasicProperties;
        var message = new Incoming(
            Guid.TryParse(properties.MessageId, out var id) ? id : Guid.Empty,
            properties.Type ?? delivery.RoutingKey,
            Encoding.UTF8.GetString(delivery.Body.Span));

        // The consume span continues the trace of the publisher: the traceparent travelled as a message header.
        ActivityContext.TryParse(HeaderText(properties, "traceparent"), null, true, out var parent);
        using var activity = MessagingTelemetry.Source.StartActivity($"{message.Type} process", ActivityKind.Consumer, parent);
        activity?.SetTag("messaging.system", "rabbitmq");
        activity?.SetTag("messaging.message.id", message.MessageId.ToString());
        CorrelationContext.Current = properties.CorrelationId;
        using var logScope = logger.BeginScope(new Dictionary<string, object>
        {
            ["correlationId"] = properties.CorrelationId ?? "-",
            ["messageId"] = message.MessageId,
        });

        try
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await ProcessOnceAsync(message, ct);
                    break;
                }
                catch (Exception ex) when (attempt < rabbit.Options.MaxAttempts && !ct.IsCancellationRequested)
                {
                    logger.LogWarning(ex, "Handling {Type} failed (attempt {Attempt}); retrying", message.Type, attempt);
                    var pause = 200 * Math.Pow(2, attempt - 1) + Random.Shared.Next(0, 100);
                    await Task.Delay(TimeSpan.FromMilliseconds(pause), ct);
                }
            }
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken: ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Giving up on {Type} {MessageId}: it goes to the dead-letter queue", message.Type, message.MessageId);
            MessagingTelemetry.Consumed.Add(1, new KeyValuePair<string, object?>("result", "failed"));
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false, cancellationToken: ct);
        }
    }

    private async Task ProcessOnceAsync(Incoming message, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TDb>();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var queue = rabbit.Options.Queue;
        var fresh = await db.Database.ExecuteSqlAsync(
            $"INSERT INTO inbox_messages (consumer, message_id) VALUES ({queue}, {message.MessageId}) ON CONFLICT DO NOTHING", ct);
        if (fresh == 0)
        {
            MessagingTelemetry.Consumed.Add(1, new KeyValuePair<string, object?>("result", "duplicate"));
            return;
        }
        foreach (var handler in scope.ServiceProvider.GetServices<IMessageHandler<TDb>>().Where(h => h.Types.Contains(message.Type)))
        {
            await handler.HandleAsync(db, message, ct);
        }
        if (db.ChangeTracker.HasChanges())
        {
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
        MessagingTelemetry.Consumed.Add(1, new KeyValuePair<string, object?>("result", "processed"));
    }

    // AMQP delivers string header values as bytes.
    private static string? HeaderText(IReadOnlyBasicProperties properties, string name) =>
        properties.Headers is { } headers && headers.TryGetValue(name, out var value)
            ? value switch { byte[] bytes => Encoding.UTF8.GetString(bytes), string text => text, _ => null }
            : null;
}
