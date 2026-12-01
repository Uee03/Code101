using NetArchTest.Rules;
using TasksTeams.Host.Endpoints;

namespace TasksTeams.ArchitectureTests;

public sealed class EndpointRulesTests
{
    [Fact]
    public void Host_endpoints_are_sealed()
    {
        // TODO 1: select the types in the namespace TasksTeams.Host.Endpoints whose name ends with "Endpoint"
        // (start from Types.InAssembly(typeof(HealthEndpoint).Assembly)) and require that they are sealed.
        throw new NotImplementedException();
    }

    [Fact]
    public void Module_endpoints_are_sealed()
    {
        // TODO 2: do the same for the four module assemblies (IdentityModule.Assembly, TeamsModule.Assembly,
        // TasksModule.Assembly, NotificationsModule.Assembly). The namespace to look in is "<assembly name>.Endpoints".
        throw new NotImplementedException();
    }
}
