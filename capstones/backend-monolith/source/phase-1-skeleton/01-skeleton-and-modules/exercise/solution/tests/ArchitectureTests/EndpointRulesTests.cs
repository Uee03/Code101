using System.Reflection;
using NetArchTest.Rules;
using TasksTeams.Host.Endpoints;
using TasksTeams.Identity;
using TasksTeams.Notifications;
using TasksTeams.Tasks;
using TasksTeams.Teams;

namespace TasksTeams.ArchitectureTests;

public sealed class EndpointRulesTests
{
    private static readonly Assembly[] ModuleAssemblies =
    [
        IdentityModule.Assembly,
        TeamsModule.Assembly,
        TasksModule.Assembly,
        NotificationsModule.Assembly,
    ];

    [Fact]
    public void Host_endpoints_are_sealed()
    {
        var result = Types.InAssembly(typeof(HealthEndpoint).Assembly)
            .That().ResideInNamespace("TasksTeams.Host.Endpoints").And().HaveNameEndingWith("Endpoint")
            .Should().BeSealed()
            .GetResult();
        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Module_endpoints_are_sealed()
    {
        foreach (var module in ModuleAssemblies)
        {
            var result = Types.InAssembly(module)
                .That().ResideInNamespace($"{module.GetName().Name}.Endpoints").And().HaveNameEndingWith("Endpoint")
                .Should().BeSealed()
                .GetResult();
            Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
        }
    }
}
