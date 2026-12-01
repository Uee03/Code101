namespace TasksTeams.Identity.Contracts;

// The caller, as every module sees it. Built by the Identity module from the validated token; no module reads claims itself.
public interface ICurrentUser
{
    Guid Id { get; }
    string Username { get; }
    string? Email { get; }
    string? DisplayName { get; }
    IReadOnlySet<string> Roles { get; }
    IReadOnlySet<string> Scopes { get; }
    bool IsAdmin { get; }
}
