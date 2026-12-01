using Code101.Kit;
using Code101.TasksService.Access;
using Code101.TasksService.Data;
using Code101.TasksService.Endpoints;
using Code101.TasksService.Messaging;

var builder = WebApplication.CreateBuilder(args);
builder.AddKitDefaults("tasks-service");
builder.Services.AddKitData<TasksDbContext>(builder.Configuration);
// Publishes the events that the endpoints record in the outbox table, and consumes the team events that keep the local copy fresh.
builder.Services.AddKitPublisher<TasksDbContext>(builder.Configuration);
builder.Services.AddKitConsumer<TasksDbContext>(builder.Configuration);
builder.Services.AddScoped<IMessageHandler<TasksDbContext>, TeamEventHandlers>();
builder.Services.AddScoped<IMessageHandler<TasksDbContext>, TeamDeletionHandlers>();
// Tokens are validated here again, even though the gateway did it: a request that bypasses the gateway is still checked (ADR-10).
builder.Services.AddKeycloakJwt(builder.Configuration);
builder.Services.AddKitAuthorization();

// The one synchronous call to another service, inside the resilience pipeline. The pipeline owns the timeouts
// (a timeout per attempt and one for the whole call), so the plain HttpClient.Timeout of chapter 3 is gone.
builder.Services.AddHttpClient<TeamsClient>(client =>
    client.BaseAddress = new Uri(builder.Configuration["Services:Teams:BaseUrl"] ?? "http://teams-service:8080"))
    .AddKitResilience(builder.Configuration, "Teams");
builder.Services.AddScoped<TeamDirectory>();
builder.Services.AddScoped<TeamAccess>();

var app = builder.Build();

app.UseKitDefaults();
app.UseAuthentication();
app.UseAuthorization();

app.MapKitHealth();
app.MapProjects();
app.MapTasks();
app.MapComments();
app.MapKitAudit<TasksDbContext>();

app.Run();
