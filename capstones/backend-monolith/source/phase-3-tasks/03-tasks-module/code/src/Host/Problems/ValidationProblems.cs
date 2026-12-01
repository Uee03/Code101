using System.Text.Json;
using FluentValidation.Results;
using TasksTeams.BuildingBlocks.Problems;

namespace TasksTeams.Host.Problems;

public static class ValidationProblems
{
    // Plugged into FastEndpoints. A rule of ours that fails becomes a 422 with errors[]. A failure without an error code
    // did not come from our rules: the JSON, a route value or a query value could not be read, which is a 400.
    public static object Build(List<ValidationFailure> failures, HttpContext context, int status)
    {
        if (failures.All(f => string.IsNullOrEmpty(f.ErrorCode)))
        {
            status = StatusCodes.Status400BadRequest;
            context.Response.StatusCode = status;
        }
        var errors = failures
            .Where(f => f.PropertyName != "SerializerErrors")
            .Select(f => new FieldError(ToPointer(f.PropertyName),
                status == StatusCodes.Status400BadRequest ? "is unknown or has the wrong type" : f.ErrorMessage))
            .ToList();
        var detail = status == StatusCodes.Status400BadRequest
            ? "The request could not be read: the JSON is malformed, or a field, path value or query value is unknown or has the wrong type."
            : "One or more fields are invalid.";
        return ProblemResponses.Build(context, status, detail, errors: errors.Count == 0 ? null : errors);
    }

    // "Name" becomes "/name", "Items[0].Title" becomes "/items[0]/title"; a failure about the whole body has no name and becomes "".
    private static string ToPointer(string propertyName) =>
        propertyName.Length == 0
            ? ""
            : "/" + string.Join('/', propertyName.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}
