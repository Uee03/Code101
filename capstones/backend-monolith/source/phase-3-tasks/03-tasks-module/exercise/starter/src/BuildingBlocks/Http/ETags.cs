using System.Globalization;
using TasksTeams.BuildingBlocks.Problems;

namespace TasksTeams.BuildingBlocks.Http;

// A strong ETag is the quoted row version, for example "3". If-Match carries the version the client last saw.
public static class ETags
{
    public static string Format(int version) => $"\"{version}\"";

    public static void Set(HttpContext context, int version) => context.Response.Headers.ETag = Format(version);

    // Missing header: 428. Anything that is not a quoted number: 400.
    public static int RequireIfMatch(string? ifMatch)
    {
        if (string.IsNullOrWhiteSpace(ifMatch))
        {
            throw ProblemException.PreconditionRequired();
        }
        var text = ifMatch.Trim();
        // TODO 1: a weak validator looks like W/"3". It cannot be used for If-Match: answer 400 with a clear message.
        // TODO 2: the value * means "any version". It would switch the lost-update protection off: answer 400 as well.
        if (text.Length > 2 && text[0] == '"' && text[^1] == '"'
            && int.TryParse(text.AsSpan(1, text.Length - 2), NumberStyles.None, CultureInfo.InvariantCulture, out var version))
        {
            return version;
        }
        throw ProblemException.BadRequest("If-Match must be an ETag from this API, for example \"3\".");
    }

    public static void EnsureCurrent(int current, int expected, string what)
    {
        if (current != expected)
        {
            throw ProblemException.PreconditionFailed($"The {what} changed since you read it (current version {current}).");
        }
    }

    // True when the client already holds this version (If-None-Match), so the server can answer 304.
    public static bool IsNotModified(string? ifNoneMatch, int version) =>
        ifNoneMatch is not null && ifNoneMatch.Split(',').Any(tag => tag.Trim() == Format(version));
}
