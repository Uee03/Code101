using Code101.Kit;
using Code101.TasksService.Access;
using Code101.TasksService.Data;
using Code101.TasksService.Endpoints;

var builder = WebApplication.CreateBuilder(args);
builder.AddKitDefaults("tasks-service");
builder.Services.AddKitData<TasksDbContext>(builder.Configuration);
// Tokens are validated here again, even though the gateway did it: a request that bypasses the gateway is still checked (ADR-10).
builder.Services.AddKeycloakJwt(builder.Configuration);
builder.Services.AddKitAuthorization();

// The one synchronous call to another service. Chapter 6 adds the resilience handler here.
builder.Services.AddHttpClient<TeamsClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:Teams:BaseUrl"] ?? "http://teams-service:8080");
    client.Timeout = TimeSpan.FromSeconds(5);
});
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
