using Code101.Kit;
using Code101.TeamsService.Access;
using Code101.TeamsService.Data;
using Code101.TeamsService.Endpoints;
using Code101.TeamsService.Sagas;

var builder = WebApplication.CreateBuilder(args);
builder.AddKitDefaults("teams-service");
builder.Services.AddKitData<TeamsDbContext>(builder.Configuration);
// Publishes the events that the endpoints record in the outbox table (chapter 5).
builder.Services.AddKitPublisher<TeamsDbContext>(builder.Configuration);
// The deletion saga (chapter 6): teams-service listens for the answer of tasks-service and compensates when it does not come.
builder.Services.Configure<SagaOptions>(builder.Configuration.GetSection("Saga"));
builder.Services.AddKitConsumer<TeamsDbContext>(builder.Configuration);
builder.Services.AddScoped<IMessageHandler<TeamsDbContext>, ContentHeldHandler>();
builder.Services.AddHostedService<SagaTimeoutWorker>();
// Tokens are validated here again, even though the gateway did it: a request that bypasses the gateway is still checked (ADR-10).
builder.Services.AddKeycloakJwt(builder.Configuration);
builder.Services.AddKitAuthorization();
builder.Services.AddScoped<TeamAccess>();

var app = builder.Build();

app.UseKitDefaults();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<UserProvisioningMiddleware>();

app.MapKitHealth();
app.MapPlatform();
app.MapTeams();
app.MapMembers();
app.MapInternal();
app.MapSagas();
app.MapKitAudit<TeamsDbContext>();

app.Run();
