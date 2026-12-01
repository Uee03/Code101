using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Code101.Kit;

// Everything the messaging code reports about itself. The names start with "Code101." so Telemetry.cs picks them up without a registration.
public static class MessagingTelemetry
{
    public static readonly ActivitySource Source = new("Code101.Messaging");

    private static readonly Meter Meter = new("Code101.Messaging");
    private static long _pending;

    public static readonly Counter<long> Published = Meter.CreateCounter<long>("outbox.published");
    public static readonly Histogram<double> PublishLag = Meter.CreateHistogram<double>("outbox.publish.lag", unit: "s");
    public static readonly Counter<long> Consumed = Meter.CreateCounter<long>("inbox.messages");

    // Outbox rows not yet confirmed by the broker: the number to alert on (a growing value means the broker or the relay is down).
    public static readonly ObservableGauge<long> PendingGauge = Meter.CreateObservableGauge("outbox.pending", () => Interlocked.Read(ref _pending));

    public static void SetPending(long value) => Interlocked.Exchange(ref _pending, value);
}
