namespace TasksTeams.Identity.Contracts;

public sealed record UserSummary(Guid Id, string Username, string DisplayName);

public sealed record UserProfile(Guid Id, string Username, string Email, string DisplayName);

// What other modules may ask the Identity module. Three questions, all read-only; nobody sees the users table.
public interface IIdentityApi
{
    Task<IReadOnlyDictionary<Guid, UserSummary>> GetUsersAsync(IEnumerable<Guid> ids, CancellationToken ct);

    Task<UserProfile?> GetProfileAsync(Guid id, CancellationToken ct);

    Task<bool> ExistsAsync(Guid id, CancellationToken ct);
}
