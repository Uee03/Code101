using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Npgsql;

namespace TasksTeams.BuildingBlocks.Messaging;

public sealed class OutboxOptions
{
    public int PollMilliseconds { get; init; } = 500;
    public int BatchSize { get; init; } = 20;
    public int MaxAttempts { get; init; } = 5;
}

// A module that has an outbox table registers its schema here, so the dispatcher knows where to look.
public sealed record OutboxSource(string Schema);

// Delivers pending messages now. Used by reads that must see the effect of the caller's own writes (the audit log).
public interface IOutboxDrain
{
    Task<int> DrainAsync(CancellationToken ct);
}

// Delivers the messages of every module's outbox to the handlers, in this process.
// At least once: a message is marked processed only after all its handlers succeeded. A failure counts an attempt, waits
// with exponential backoff, and after MaxAttempts the message is dead-lettered (dead_at is set) so it stops blocking.
// FOR UPDATE SKIP LOCKED lets several dispatchers (the loop, a drain, a second instance) work without taking the same row.
public sealed partial class OutboxDispatcher(NpgsqlDataSource dataSource, IEnumerable<OutboxSource> sources,
    IEnumerable<EventRoute> routes, IServiceScopeFactory scopes, IOptions<OutboxOptions> options,
    ILogger<OutboxDispatcher> logger) : BackgroundService, IOutboxDrain
{
    private const int MaxPassesPerDrain = 10;

    private readonly ILookup<string, EventRoute> _routes = routes.ToLookup(route => route.EventName);
    private readonly SemaphoreSlim _gate = new(1, 1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(options.Value.PollMilliseconds));
        try
        {
            do
            {
                await DrainAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // the host is stopping
        }
    }

    public async Task<int> DrainAsync(CancellationToken ct)
    {
        // One pass at a time inside this process: a drain waits for the loop's pass to finish instead of skipping its rows.
        await _gate.WaitAsync(ct);
        var total = 0;
        try
        {
            for (var pass = 0; pass < MaxPassesPerDrain; pass++)
            {
                var delivered = 0;
                foreach (var source in sources)
                {
                    delivered += await DrainSchemaAsync(source.Schema, ct);
                }
                total += delivered;
                if (delivered == 0)
                {
                    break;
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "The outbox pass failed; it will be tried again");
        }
        finally
        {
            _gate.Release();
        }
        return total;
    }

    private async Task<int> DrainSchemaAsync(string schema, CancellationToken ct)
    {
        // The schema name is registered by our own modules, but it ends up in SQL text, so it is checked anyway.
        if (!SchemaName().IsMatch(schema))
        {
            throw new InvalidOperationException($"'{schema}' is not a valid schema name.");
        }
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        var batch = new List<(Guid Id, string Type, string Payload, DateTimeOffset OccurredAt, int Attempts)>();
        await using (var select = new NpgsqlCommand(
            $"""
             SELECT id, type, payload::text, occurred_at, attempts FROM {schema}.outbox_messages
              WHERE processed_at IS NULL AND dead_at IS NULL AND available_at <= now()
              ORDER BY seq LIMIT @batch FOR UPDATE SKIP LOCKED
             """, connection, transaction))
        {
            select.Parameters.AddWithValue("batch", options.Value.BatchSize);
            await using var reader = await select.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                batch.Add((reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetFieldValue<DateTimeOffset>(3),
                    reader.GetInt32(4)));
            }
        }
        foreach (var message in batch)
        {
            var error = await DeliverAsync(message.Id, message.Type, message.Payload, message.OccurredAt, ct);
            var tag = new KeyValuePair<string, object?>("event", message.Type);
            await using var update = error is null
                ? new NpgsqlCommand(
                    $"UPDATE {schema}.outbox_messages SET processed_at = now(), attempts = attempts + 1 WHERE id = @id",
                    connection, transaction)
                : new NpgsqlCommand(
                    $"""
                     UPDATE {schema}.outbox_messages
                        SET attempts = attempts + 1, last_error = @error,
                            available_at = now() + make_interval(secs => 5 * power(2, attempts)),
                            dead_at = CASE WHEN attempts + 1 >= @max THEN now() END
                      WHERE id = @id
                     """, connection, transaction);
            update.Parameters.AddWithValue("id", message.Id);
            if (error is null)
            {
                OutboxMetrics.Delivered.Add(1, tag);
            }
            else
            {
                update.Parameters.AddWithValue("error", error);
                update.Parameters.AddWithValue("max", options.Value.MaxAttempts);
                OutboxMetrics.Failed.Add(1, tag);
                if (message.Attempts + 1 >= options.Value.MaxAttempts)
                {
                    OutboxMetrics.DeadLettered.Add(1, tag);
                    logger.LogError("Message {MessageId} of {Event} is dead-lettered after {Attempts} attempts: {Error}",
                        message.Id, message.Type, message.Attempts + 1, error);
                }
            }
            await update.ExecuteNonQueryAsync(ct);
        }
        await using (var pending = new NpgsqlCommand(
            $"SELECT count(*) FROM {schema}.outbox_messages WHERE processed_at IS NULL AND dead_at IS NULL", connection, transaction))
        {
            OutboxMetrics.SetPending(schema, (long)(await pending.ExecuteScalarAsync(ct))!);
        }
        await transaction.CommitAsync(ct);
        return batch.Count;
    }

    // Returns null when every handler succeeded, otherwise a short description of the failure.
    private async Task<string?> DeliverAsync(Guid id, string type, string payload, DateTimeOffset occurredAt, CancellationToken ct)
    {
        using var activity = OutboxMetrics.Source.StartActivity($"outbox deliver {type}");
        activity?.SetTag("messaging.message.id", id);
        var started = Stopwatch.GetTimestamp();
        try
        {
            var matching = _routes[type].ToList();
            if (matching.Count == 0)
            {
                logger.LogInformation("No handler subscribes to {Event}; message {MessageId} is marked processed", type, id);
                return null;
            }
            await using var scope = scopes.CreateAsyncScope();
            foreach (var route in matching)
            {
                await route.Invoke(scope.ServiceProvider, payload, new MessageContext(id, occurredAt), ct);
                logger.LogInformation("Delivered {Event} {MessageId} to {Handler}", type, id, route.HandlerName);
            }
            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Handler failed for {Event} {MessageId}", type, id);
            activity?.SetStatus(ActivityStatusCode.Error);
            var text = $"{ex.GetType().Name}: {ex.Message}";
            return text.Length <= 500 ? text : text[..500];
        }
        finally
        {
            OutboxMetrics.DeliveryDuration.Record(Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                new KeyValuePair<string, object?>("event", type));
        }
    }

    [GeneratedRegex("^[a-z][a-z_]{0,30}$")]
    private static partial Regex SchemaName();
}

public static class OutboxDispatcherExtensions
{
    // Call it after the modules are registered: hosted services start in registration order, so the migrator runs first.
    public static IServiceCollection AddOutboxDispatcher(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OutboxOptions>(configuration.GetSection("Outbox"));
        services.AddSingleton<OutboxDispatcher>();
        services.AddSingleton<IOutboxDrain>(provider => provider.GetRequiredService<OutboxDispatcher>());
        services.AddHostedService(provider => provider.GetRequiredService<OutboxDispatcher>());
        return services;
    }
}
