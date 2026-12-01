using Code101.Kit;

var builder = WebApplication.CreateBuilder(args);
builder.AddKitDefaults("teams-service");

var app = builder.Build();

app.UseKitDefaults();
app.MapKitHealth();

app.MapGet("/v1/teams", () => Results.Json(new
{
    items = Array.Empty<object>(),
    page = new { limit = 25, nextCursor = (string?)null },
}));

app.MapGet("/v1/users", () => Results.Json(new
{
    items = Array.Empty<object>(),
    page = new { limit = 25, nextCursor = (string?)null },
}));

app.MapGet("/v1/me", () =>
{
    throw new ProblemException(StatusCodes.Status501NotImplemented, "Arrives in chapter 2.");
});

app.Run();
