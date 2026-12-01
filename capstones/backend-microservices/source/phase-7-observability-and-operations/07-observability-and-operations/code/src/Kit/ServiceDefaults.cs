namespace Code101.Kit;

public static class ServiceDefaults
{
    // What every process of the system shares: JSON logs, telemetry, problem details, a body size limit, correlation ids on outgoing calls.
    public static WebApplicationBuilder AddKitDefaults(this WebApplicationBuilder builder, string serviceName)
    {
        builder.Logging.ClearProviders();
        builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);
        builder.AddKitTelemetry(serviceName);

        // Limits that stop one client from using all the memory or connections (OWASP API4).
        builder.WebHost.ConfigureKestrel(kestrel =>
        {
            kestrel.AddServerHeader = false;
            kestrel.Limits.MaxRequestBodySize = 1_048_576;
            kestrel.Limits.MaxRequestHeadersTotalSize = 32 * 1024;
            kestrel.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(15);
        });

        builder.Services.AddExceptionHandler<ProblemExceptionHandler>();
        builder.Services.AddProblemDetails();
        builder.Services.AddTransient<CorrelationHandler>();
        builder.Services.ConfigureHttpClientDefaults(http => http.AddHttpMessageHandler<CorrelationHandler>());
        return builder;
    }

    // The same order in every process: correlation id first, so even the error response carries it.
    public static WebApplication UseKitDefaults(this WebApplication app)
    {
        app.UseMiddleware<CorrelationMiddleware>();
        app.UseMiddleware<RequestLoggingMiddleware>();
        app.UseExceptionHandler();
        app.UseStatusCodePages(ProblemResponses.WriteStatusCodeAsync);
        return app;
    }
}
