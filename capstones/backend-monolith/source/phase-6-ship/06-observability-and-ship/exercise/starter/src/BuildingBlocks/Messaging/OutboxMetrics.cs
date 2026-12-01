using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace TasksTeams.BuildingBlocks.Messaging;

// The numbers and spans of the outbox. Names are constants so the Host can subscribe to them without a reference to a type.
public static class OutboxMetrics
{
    public const string MeterName = "TasksTeams.Outbox";
    public const string ActivitySourceName = "TasksTeams.Outbox";

    public static readonly ActivitySource Source = new(ActivitySourceName);

    private static readonly Meter Meter = new(MeterName);
    private static readonly ConcurrentDictionary<string, long> Pending = new();

    public static readonly Counter<long> Delivered =
        Meter.CreateCounter<long>("outbox.delivered", description: "Messages delivered to all their handlers");

    public static readonly Counter<long> Failed =
        Meter.CreateCounter<long>("outbox.failed", description: "Delivery attempts that failed and will be retried or dead-lettered");

    public static readonly Counter<long> DeadLettered =
        Meter.CreateCounter<long>("outbox.dead_lettered", description: "Messages that used all their attempts");

    // TODO 1: add a Histogram<double> named DeliveryDuration, created with Meter.CreateHistogram<double>("outbox.delivery.duration",
    // unit: "ms", description: ...). TODO 2 (in OutboxDispatcher.DeliverAsync): measure each delivery with a Stopwatch and record it.

    static OutboxMetrics()
    {
        Meter.CreateObservableGauge("outbox.pending",
            () => Pending.Select(entry => new Measurement<long>(entry.Value, new KeyValuePair<string, object?>("schema", entry.Key))),
            description: "Messages waiting for delivery, per module schema");
    }

    public static void SetPending(string schema, long count) => Pending[schema] = count;
}
