namespace TasksTeams.Identity.Data;

// The row of identity.users. Only this module sees it; everybody else asks IIdentityApi.
internal sealed class User
{
    public Guid Id { get; set; }
    public string Username { get; set; } = "";
    public string Email { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
