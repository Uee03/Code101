using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Code101.Kit;

public sealed class OutboxOptions
{
    public int PollMilliseconds { get; init; } = 500;
    public int BatchSize { get; init; } = 50;
    public int RetentionHours { get; init; } = 24;
}

// The relay: reads the outbox rows that were written with the business changes and publishes them, oldest first.
// FOR UPDATE SKIP LOCKED lets two instances of a service share the work without publishing a row twice at the same time.
// A row is marked published only after the broker confirmed it. If the process dies between the confirm and the commit the
// row is published again: delivery is at least once, and the consumers' inbox tables make the second copy harmless.
public sealed class OutboxRelay<TDb>(IServiceScopeFactory scopes, RabbitPublisher publisher, IOptions<OutboxOptions> options,
    ILogger<OutboxRelay<TDb>> logger) : BackgroundService where TDb : ServiceDbContext
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var lastCleanup = DateTimeOffset.MinValue;
        while (!stoppingToken.IsCancellationRequested)
        {
            var published = 0;
            try
            {
                published = await PublishBatchAsync(stoppingToken);
                if (DateTimeOffset.UtcNow - lastCleanup > TimeSpan.FromMinutes(1))
                {
                    await CleanupAsync(stoppingToken);
                    lastCleanup = DateTimeOffset.UtcNow;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "The outbox relay failed; it will try again");
            }
            if (published == 0)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(options.Value.PollMilliseconds), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    private async Task<int> PublishBatchAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TDb>();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var batch = await db.Outbox
            .FromSql($"SELECT * FROM outbox_messages WHERE published_at IS NULL ORDER BY id LIMIT {options.Value.BatchSize} FOR UPDATE SKIP LOCKED")
            .ToListAsync(ct);
        var published = 0;
        foreach (var message in batch)
        {
            // The publish span continues the trace of the request that wrote the row.
            ActivityContext.TryParse(message.TraceParent, null, true, out var parent);
            using var activity = MessagingTelemetry.Source.StartActivity($"{message.Type} publish", ActivityKind.Producer, parent);
            activity?.SetTag("messaging.system", "rabbitmq");
            activity?.SetTag("messaging.message.id", message.MessageId.ToString());
            try
            {
                await publisher.PublishAsync(message, ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Publishing {Type} failed; the rest of the batch waits", message.Type);
                break;
            }
            var now = DateTimeOffset.UtcNow;
            message.PublishedAt = now;
            MessagingTelemetry.Published.Add(1, new KeyValuePair<string, object?>("type", message.Type));
            MessagingTelemetry.PublishLag.Record((now - message.CreatedAt).TotalSeconds);
            published++;
        }
        await db.SaveChangesAsync(ct);
        MessagingTelemetry.SetPending(await db.Outbox.CountAsync(m => m.PublishedAt == null, ct));
        await transaction.CommitAsync(ct);
        return published;
    }

    // Published rows are only kept for a while (they are a log of what was sent, not an archive).
    private async Task CleanupAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TDb>();
        var cutoff = DateTimeOffset.UtcNow.AddHours(-options.Value.RetentionHours);
        await db.Outbox.Where(m => m.PublishedAt < cutoff).ExecuteDeleteAsync(ct);
    }
}
