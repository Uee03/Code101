using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics;

namespace TasksTeams.BuildingBlocks.Problems;

public sealed record FieldError(string Pointer, string Detail);

// RFC 9457 problem details. Null members are left out of the JSON.
public sealed record ProblemBody(
    string Type,
    string Title,
    int Status,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Detail,
    string Instance,
    string TraceId,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Code,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<FieldError>? Errors);

public static class ProblemResponses
{
    private const string TypeBase = "https://code101.example/problems/";
    private const string ContentType = "application/problem+json";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static (string Slug, string Title) Describe(int status) => status switch
    {
        400 => ("bad-request", "Bad request"),
        401 => ("unauthorized", "Unauthorized"),
        403 => ("forbidden", "Forbidden"),
        404 => ("not-found", "Not found"),
        409 => ("conflict", "Conflict"),
        412 => ("precondition-failed", "Precondition failed"),
        405 => ("bad-request", "Method not allowed"),
        413 => ("payload-too-large", "Payload too large"),
        415 => ("bad-request", "Unsupported media type"),
        422 => ("validation-error", "Validation failed"),
        428 => ("precondition-required", "Precondition required"),
        429 => ("rate-limited", "Too many requests"),
        503 => ("internal-error", "Service unavailable"),
        >= 500 => ("internal-error", "Internal server error"),
        _ => ("bad-request", "Request failed"),
    };

    public static ProblemBody Build(HttpContext context, int status, string? detail = null, string? code = null,
        IReadOnlyList<FieldError>? errors = null)
    {
        var (slug, title) = Describe(status);
        var traceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
        return new ProblemBody(TypeBase + slug, title, status, detail, context.Request.Path, traceId, code, errors);
    }

    public static Task WriteAsync(HttpContext context, int status, string? detail = null, string? code = null,
        IReadOnlyList<FieldError>? errors = null)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(Build(context, status, detail, code, errors), Json, ContentType,
            context.RequestAborted);
    }

    // Called for responses that have a status code but no body, for example an unknown route (404).
    public static Task WriteStatusCodeAsync(StatusCodeContext context)
    {
        var http = context.HttpContext;
        return WriteAsync(http, http.Response.StatusCode);
    }
}
