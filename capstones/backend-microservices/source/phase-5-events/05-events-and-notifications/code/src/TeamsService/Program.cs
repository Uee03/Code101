using Code101.Kit;
using Code101.TeamsService.Access;
using Code101.TeamsService.Data;
using Code101.TeamsService.Endpoints;

var builder = WebApplication.CreateBuilder(args);
builder.AddKitDefaults("teams-service");
builder.Services.AddKitData<TeamsDbContext>(builder.Configuration);
// Publishes the events that the endpoints record in the outbox table (chapter 5).
builder.Services.AddKitPublisher<TeamsDbContext>(builder.Configuration);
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
app.MapKitAudit<TeamsDbContext>();

app.Run();
