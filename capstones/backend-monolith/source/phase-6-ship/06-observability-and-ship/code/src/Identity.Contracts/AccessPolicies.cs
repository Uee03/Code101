namespace TasksTeams.Identity.Contracts;

// Names of the authorization policies. Effective permission is the intersection of the token's scope and the user's role.
// The Identity module defines what each name means; every other module only uses the names.
public static class AccessPolicies
{
    public const string Read = "TasksRead";
    public const string Write = "TasksWrite";
    public const string AdminWrite = "AdminWrite";
    public const string AdminOnly = "AdminOnly";
}
