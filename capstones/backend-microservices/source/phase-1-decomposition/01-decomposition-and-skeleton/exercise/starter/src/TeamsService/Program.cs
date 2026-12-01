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

// TODO 1: answer GET /v1/users with the same empty page shape as /v1/teams (the gateway already routes it).
// TODO 2: answer GET /v1/me with a 501 problem: throw a ProblemException with the detail "Arrives in chapter 2."
//         Hint: new ProblemException(StatusCodes.Status501NotImplemented, "...").

app.Run();
