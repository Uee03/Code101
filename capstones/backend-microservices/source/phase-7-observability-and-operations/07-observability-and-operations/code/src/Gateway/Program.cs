using Code101.Gateway;
using Code101.Kit;

var builder = WebApplication.CreateBuilder(args);

// One routes file per service: a chapter that adds a service adds a file and one line here.
builder.Configuration.AddJsonFile("routes.teams.json", optional: false, reloadOnChange: false);
builder.Configuration.AddJsonFile("routes.tasks.json", optional: false, reloadOnChange: false);
builder.Configuration.AddJsonFile("routes.notifications.json", optional: false, reloadOnChange: false);

builder.AddKitDefaults("gateway");
builder.Services.AddGatewayHealth();

// The edge checks that the token is a valid one (signature, issuer, audience, expiry). What the caller may do is decided
// by the service that owns the data: the gateway does not know teams or tasks.
builder.Services.AddKeycloakJwt(builder.Configuration);
builder.Services.AddAuthorization(options => options.AddPolicy("authenticated", policy => policy.RequireAuthenticatedUser()));
builder.Services.Configure<RateLimitOptions>(builder.Configuration.GetSection("RateLimit"));
builder.Services.AddSingleton(TimeProvider.System);

// Only the two local web clients may call the API from a browser.
builder.Services.AddCors(cors => cors.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
    .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
    .WithHeaders("Authorization", "Content-Type", "If-Match", "If-None-Match", "Idempotency-Key", "X-Correlation-Id")
    .WithExposedHeaders("ETag", "Location", "RateLimit-Limit", "RateLimit-Remaining", "RateLimit-Reset", "Retry-After",
        "Idempotent-Replayed", "X-Correlation-Id", "X-Saga-Id")));

builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

app.UseKitDefaults();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseCors();
app.UseAuthentication();
app.UseMiddleware<RateLimitMiddleware>();
app.UseAuthorization();
app.UseMiddleware<UpstreamErrorMiddleware>();
app.MapKitHealth();
app.MapGatewayHealth();
app.MapReverseProxy();

app.Run();
