using System.Text.Json;

namespace Code101.Kit;

public static class Bodies
{
    // Strict: a field the request class does not know is an error, not something to ignore (OWASP API3).
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
    };

    // Reads the request body ourselves instead of using the framework's binding, so a PATCH with the
    // content type application/merge-patch+json and every error case behave the same way.
    public static async Task<T> ReadAsync<T>(HttpContext http) where T : class
    {
        try
        {
            var body = await JsonSerializer.DeserializeAsync<T>(http.Request.Body, Options, http.RequestAborted);
            return body ?? throw ProblemException.BadRequest("The request body is required.");
        }
        catch (JsonException)
        {
            throw ProblemException.BadRequest(
                "The request could not be read: the JSON is malformed, or a field is unknown or has the wrong type.");
        }
    }
}

// Collects field errors and throws one 422 with errors[] (JSON Pointers) at the end.
public sealed class Validator
{
    private readonly List<FieldError> _errors = [];

    public Validator Check(bool valid, string pointer, string detail)
    {
        if (!valid)
        {
            _errors.Add(new FieldError(pointer, detail));
        }
        return this;
    }

    public void ThrowIfInvalid()
    {
        if (_errors.Count > 0)
        {
            throw ProblemException.Invalid(_errors);
        }
    }
}
