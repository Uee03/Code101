using System.Net;
using Code101.Kit;

namespace Code101.TasksService.Access;

// The answer of teams-service's internal membership call. This is tasks-service's OWN copy of the shape (the consumer owns it);
// the contract test in chapter 7 checks that teams-service still produces it.
public sealed record MembershipReply(Guid TeamId, string TeamName, Guid UserId, string? Role);

// The only synchronous call tasks-service makes to another service (ADR-09). Chapter 6 adds timeouts, retries, a circuit breaker and a bulkhead to it.
public sealed class TeamsClient(HttpClient http, IHttpContextAccessor accessor)
{
    // Null when the team does not exist (or is being deleted). Otherwise the user's role in it, null when not a member.
    public async Task<MembershipReply?> GetMembershipAsync(Guid teamId, Guid userId, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/internal/teams/{teamId}/members/{userId}");
        // Relay the caller's own credentials, so the callee authorizes the same user (ADR-10).
        var incoming = accessor.HttpContext?.Request.Headers;
        if (incoming is not null)
        {
            foreach (var name in new[] { "Authorization", DevStandInHandler.Header })
            {
                if (incoming.TryGetValue(name, out var value))
                {
                    request.Headers.TryAddWithoutValidation(name, value.ToString());
                }
            }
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
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            throw ProblemException.Unavailable("teams-service did not answer in time.");
        }
    }
}
