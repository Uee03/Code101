using Code101.Kit;

var builder = WebApplication.CreateBuilder(args);
builder.AddKitDefaults("teams-service");

var app = builder.Build();

app.UseKitDefaults();
app.MapKitHealth();

// A stub for the walking skeleton: the real list arrives in chapter 2. It already has the contract's page shape.
app.MapGet("/v1/teams", () => Results.Json(new
{
    items = Array.Empty<object>(),
    page = new { limit = 25, nextCursor = (string?)null },
}));

app.Run();
