using Code101.Kit;
using Code101.TasksService.Access;
using Code101.TasksService.Data;
using Code101.TasksService.Endpoints;

var builder = WebApplication.CreateBuilder(args);
builder.AddKitDefaults("tasks-service");
builder.Services.AddKitData<TasksDbContext>(builder.Configuration);
// A stand-in for sign-in until chapter 4 (see DevStandInAuth.cs): requests carry the header X-Dev-User: alice, bob or carol.
builder.Services.AddDevStandIn();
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
app.MapProjectStats();

app.Run();
