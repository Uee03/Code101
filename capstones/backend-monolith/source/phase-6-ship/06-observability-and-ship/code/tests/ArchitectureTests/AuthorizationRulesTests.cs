using NetArchTest.Rules;
using TasksTeams.Notifications;
using TasksTeams.Tasks;
using TasksTeams.Teams;

namespace TasksTeams.ArchitectureTests;

// Authorization rules as tests. Only the Identity module turns a token into a user; every other module receives an ICurrentUser.
// If a Teams or Tasks endpoint read claims itself, two modules would interpret the token in two ways.
public sealed class AuthorizationRulesTests
{
    [Fact]
    public void Only_the_identity_module_reads_claims()
    {
        foreach (var module in new[] { TeamsModule.Assembly, TasksModule.Assembly, NotificationsModule.Assembly })
        {
            var result = Types.InAssembly(module)
                .That().AreClasses().Or().AreInterfaces()
                .ShouldNot().HaveDependencyOnAny("System.Security.Claims", "Microsoft.AspNetCore.Authentication")
                .GetResult();
            Assert.True(result.IsSuccessful,
                $"{module.GetName().Name} reads claims or authentication types: {string.Join(", ", result.FailingTypeNames ?? [])}");
        }
    }
}
