using Npgsql;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using TasksTeams.BuildingBlocks.Messaging;

namespace TasksTeams.Host.Observability;

public static class TelemetrySetup
{
    // Traces and metrics with OpenTelemetry. Telemetry:Exporter is "none" (default), "console" (prints spans and metrics, good for
    // learning) or "otlp" (sends them to the collector at Telemetry:OtlpEndpoint, for example Jaeger in the Compose profile).
    public static IServiceCollection AddTelemetry(this IServiceCollection services, IConfiguration configuration)
    {
        var exporter = configuration["Telemetry:Exporter"] ?? "none";
        var endpoint = configuration["Telemetry:OtlpEndpoint"];
        if (exporter is not ("none" or "console" or "otlp"))
        {
            throw new InvalidOperationException("Telemetry:Exporter must be none, console or otlp.");
        }
        if (exporter == "otlp" && !Uri.TryCreate(endpoint, UriKind.Absolute, out _))
        {
            throw new InvalidOperationException("Telemetry:OtlpEndpoint must be an absolute address when the exporter is otlp.");
        }

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService("tasksteams-monolith", serviceVersion: "1.0.0"))
            .WithTracing(tracing =>
            {
                tracing
                    .AddAspNetCoreInstrumentation(options =>
                        options.Filter = context => !context.Request.Path.StartsWithSegments("/health"))
                    .AddHttpClientInstrumentation()
                    .AddNpgsql()
                    .AddSource(OutboxMetrics.ActivitySourceName);
                if (exporter == "console")
                {
                    tracing.AddConsoleExporter();
                }
                else if (exporter == "otlp")
                {
                    tracing.AddOtlpExporter(options => options.Endpoint = new Uri(endpoint!));
                }
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddMeter(OutboxMetrics.MeterName, "Npgsql");
                if (exporter == "console")
                {
                    metrics.AddConsoleExporter();
                }
                else if (exporter == "otlp")
                {
                    metrics.AddOtlpExporter(options => options.Endpoint = new Uri(endpoint!));
                }
            });
        return services;
    }
}
