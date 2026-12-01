using System.Text.Json.Serialization;
using FastEndpoints;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Host.Middleware;
using TasksTeams.Host.Observability;
using TasksTeams.Host.Problems;
using TasksTeams.Identity;
using TasksTeams.Notifications;
using TasksTeams.Tasks;
using TasksTeams.Teams;

var builder = WebApplication.CreateBuilder(args);

// Logs as one JSON object per line, easy for a log collector to read. Scopes carry the correlation id into every line.
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);

// Limits that stop one client from using all the server's memory or connections (OWASP API4).
builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.AddServerHeader = false;
    kestrel.Limits.MaxRequestBodySize = 1_048_576;
    kestrel.Limits.MaxRequestHeadersTotalSize = 32 * 1024;
    kestrel.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(15);
});

// Shared services first: the database and the migrator, which must finish before anything else starts.
builder.Services.AddBuildingBlocks(builder.Configuration);

// Each module registers itself with one call. The Host never reaches into a module's internals.
builder.Services.AddIdentityModule(builder.Configuration, builder.Environment)
    .AddTeamsModule()
    .AddTasksModule()
    .AddNotificationsModule(builder.Configuration);

// The dispatcher comes after the modules (it needs their outbox sources and handler routes) and after the migrator.
builder.Services.AddOutboxDispatcher(builder.Configuration);
builder.Services.AddTelemetry(builder.Configuration);

builder.Services.Configure<RateLimitOptions>(builder.Configuration.GetSection("RateLimit"));
builder.Services.AddSingleton(TimeProvider.System);

// Only the two local web clients may call the API from a browser.
builder.Services.AddCors(cors => cors.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
    .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
    .WithHeaders("Authorization", "Content-Type", "If-Match", "If-None-Match", "Idempotency-Key")
    .WithExposedHeaders("ETag", "Location", "RateLimit-Limit", "RateLimit-Remaining", "RateLimit-Reset", "Retry-After",
        "Idempotent-Replayed")));

// FastEndpoints scans these assemblies for endpoint classes: the Host's own and one per module.
builder.Services.AddFastEndpoints(options => options.Assemblies =
[
    typeof(Program).Assembly,
    IdentityModule.Assembly,
    TeamsModule.Assembly,
    TasksModule.Assembly,
    NotificationsModule.Assembly,
]);
builder.Services.AddExceptionHandler<ProblemExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

// "TasksTeams.Host.dll --migrate-only" applies the migrations and exits: a one-off job that holds the admin credentials,
// so that the API containers can run without them.
if (args.Contains("--migrate-only"))
{
    var migrator = app.Services.GetServices<IHostedService>().OfType<SqlMigrator>().Single();
    await migrator.StartAsync(CancellationToken.None);
    return;
}

app.UseMiddleware<RequestLoggingMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages(ProblemResponses.WriteStatusCodeAsync);
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseCors();
app.UseAuthentication();
app.UseMiddleware<RateLimitMiddleware>();
app.UseAuthorization();
app.UseUserProvisioning();
app.UseFastEndpoints(config =>
{
    config.Errors.StatusCode = StatusCodes.Status422UnprocessableEntity;
    config.Errors.ContentType = "application/problem+json";
    config.Errors.ResponseBuilder = ValidationProblems.Build;
    config.Serializer.Options.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
});

app.Run();
