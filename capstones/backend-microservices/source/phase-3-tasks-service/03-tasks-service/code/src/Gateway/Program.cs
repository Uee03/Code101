using Code101.Gateway;
using Code101.Kit;

var builder = WebApplication.CreateBuilder(args);

// One routes file per service: a chapter that adds a service adds a file and one line here.
builder.Configuration.AddJsonFile("routes.teams.json", optional: false, reloadOnChange: false);
builder.Configuration.AddJsonFile("routes.tasks.json", optional: false, reloadOnChange: false);

builder.AddKitDefaults("gateway");
builder.Services.AddGatewayHealth();
// The routes carry the policy name "authenticated". Until chapter 4 it lets everyone in, so the route files never have to change.
builder.Services.AddAuthorization(options => options.AddPolicy("authenticated", policy => policy.RequireAssertion(_ => true)));
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

app.UseKitDefaults();
app.UseAuthorization();
app.MapKitHealth();
app.MapGatewayHealth();
app.MapReverseProxy();

app.Run();
