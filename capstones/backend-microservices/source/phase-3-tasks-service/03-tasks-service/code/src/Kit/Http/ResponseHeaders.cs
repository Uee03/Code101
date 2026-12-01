namespace Code101.Kit;

public static class ResponseHeaders
{
    // Sets Location and, for versioned resources, ETag; adds Idempotent-Replayed when the answer is a replay.
    // Behind the gateway the service sees the gateway's address, so the public host comes from the X-Forwarded headers
    // (set by the proxy; nothing outside the Docker network can reach a service to forge them).
    public static void Created(HttpContext http, string path, int? version, bool replayed)
    {
        var host = http.Request.Headers["X-Forwarded-Host"].FirstOrDefault() ?? http.Request.Host.Value;
        var scheme = http.Request.Headers["X-Forwarded-Proto"].FirstOrDefault() ?? http.Request.Scheme;
        http.Response.Headers.Location = $"{scheme}://{host}{path}";
        if (version is { } v)
        {
            ETags.Set(http, v);
        }
        if (replayed)
        {
            http.Response.Headers["Idempotent-Replayed"] = "true";
        }
    }
}
