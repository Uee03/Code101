using System.Net;
using Code101.Kit;
using Polly.CircuitBreaker;
using Polly.RateLimiting;
using Polly.Timeout;

namespace Code101.TasksService.Access;

// The answer of teams-service's internal membership call. This is tasks-service's OWN copy of the shape (the consumer owns it);
// the contract test in chapter 7 checks that teams-service still produces it.
public sealed record MembershipReply(Guid TeamId, string TeamName, Guid UserId, string? Role);

// The only synchronous call tasks-service makes to another service (ADR-09). Program.cs wraps this client in the resilience pipeline
// (chapter 6): a timeout per attempt, retries with jitter, a bulkhead and a circuit breaker. The call is a GET, so a retry is safe.
public sealed class TeamsClient(HttpClient http, IHttpContextAccessor accessor, ILogger<TeamsClient> logger)
{
    // Null when the team does not exist (or is being deleted). Otherwise the user's role in it, null when not a member.
    public async Task<MembershipReply?> GetMembershipAsync(Guid teamId, Guid userId, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/internal/teams/{teamId}/members/{userId}");
        // Relay the caller's own token, so the callee authorizes the same user (ADR-10). No second credential exists to leak.
        if (accessor.HttpContext?.Request.Headers.Authorization.ToString() is { Length: > 0 } authorization)
        {
            request.Headers.TryAddWithoutValidation("Authorization", authorization);
        }
        try
        {
            using var response = await http.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<MembershipReply>(ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or TimeoutRejectedException
                                       or BrokenCircuitException or RateLimiterRejectedException
                                   && !ct.IsCancellationRequested)
        {
            // The type tells the operator which protection acted: a timeout, an open breaker, a full bulkhead, or the call itself.
            logger.LogWarning("The call to teams-service failed: {Reason}", ex.GetType().Name);
            throw ProblemException.Unavailable("teams-service is not available right now. Try again in a few seconds.");
        }
    }
}
