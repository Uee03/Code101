using Code101.Kit;
using Code101.TeamsService.Access;
using Code101.TeamsService.Data;
using Code101.TeamsService.Endpoints;

var builder = WebApplication.CreateBuilder(args);
builder.AddKitDefaults("teams-service");
builder.Services.AddKitData<TeamsDbContext>(builder.Configuration);
// A stand-in for sign-in until chapter 4 (see DevStandInAuth.cs): requests carry the header X-Dev-User: alice, bob or carol.
builder.Services.AddDevStandIn();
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
app.MapTeamStats();

app.Run();
