using System.Reflection;
using NetArchTest.Rules;
using TasksTeams.Host.Endpoints;
using TasksTeams.Identity;
using TasksTeams.Identity.Contracts;
using TasksTeams.Notifications;
using TasksTeams.SharedKernel;
using TasksTeams.Tasks;
using TasksTeams.Tasks.Contracts;
using TasksTeams.Teams;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.ArchitectureTests;

// The rules of the modular monolith as tests. The compiler already refuses a reference that is not in a .csproj;
// these tests catch the rest: a reference added by mistake, a public type that should be internal, a contract that grew a framework type.
public sealed class ModuleBoundaryTests
{
    private const string SharedKernel = "TasksTeams.SharedKernel";
    private const string BuildingBlocks = "TasksTeams.BuildingBlocks";

    private static readonly string[] ModuleNames = ["Identity", "Teams", "Tasks", "Notifications"];

    private static readonly Assembly[] ModuleAssemblies =
    [
        IdentityModule.Assembly,
        TeamsModule.Assembly,
        TasksModule.Assembly,
        NotificationsModule.Assembly,
    ];

    private static readonly Assembly[] ContractAssemblies =
    [
        typeof(ICurrentUser).Assembly,
        typeof(ITeamsApi).Assembly,
        typeof(TaskAssigned).Assembly,
    ];

    // For each module implementation: the only TasksTeams assemblies its code may use.
    private static readonly Dictionary<string, string[]> AllowedReferences = new()
    {
        ["TasksTeams.Identity"] = [SharedKernel, BuildingBlocks, "TasksTeams.Identity.Contracts"],
        ["TasksTeams.Teams"] = [SharedKernel, BuildingBlocks, "TasksTeams.Identity.Contracts", "TasksTeams.Teams.Contracts"],
        ["TasksTeams.Tasks"] =
            [SharedKernel, BuildingBlocks, "TasksTeams.Identity.Contracts", "TasksTeams.Teams.Contracts", "TasksTeams.Tasks.Contracts"],
        ["TasksTeams.Notifications"] = [SharedKernel, BuildingBlocks, "TasksTeams.Identity.Contracts", "TasksTeams.Tasks.Contracts"],
    };

    [Fact]
    public void Module_implementations_reference_only_allowed_projects()
    {
        foreach (var module in ModuleAssemblies)
        {
            var name = module.GetName().Name!;
            var illegal = ProjectReferencesOf(module).Except(AllowedReferences[name]).ToArray();
            Assert.True(illegal.Length == 0, $"{name} references {string.Join(", ", illegal)}");
        }
    }

    [Fact]
    public void Contracts_reference_only_the_shared_kernel()
    {
        foreach (var contracts in ContractAssemblies)
        {
            var illegal = ProjectReferencesOf(contracts).Except([SharedKernel]).ToArray();
            Assert.True(illegal.Length == 0, $"{contracts.GetName().Name} references {string.Join(", ", illegal)}");
        }
    }

    [Fact]
    public void Contracts_are_framework_free()
    {
        foreach (var contracts in ContractAssemblies)
        {
            var result = Types.InAssembly(contracts)
                .That().AreClasses().Or().AreInterfaces()
                .ShouldNot().HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Npgsql", "Microsoft.AspNetCore", "FastEndpoints")
                .GetResult();
            Assert.True(result.IsSuccessful, Failing(result));
        }
    }

    [Fact]
    public void Module_internals_are_not_public()
    {
        foreach (var module in ModuleAssemblies)
        {
            // The only public type of a module is its entry class. Endpoints, data and handlers are internal.
            var leaked = module.GetExportedTypes()
                .Where(t => !t.Name.EndsWith("Module", StringComparison.Ordinal))
                .Select(t => t.FullName!)
                .ToArray();
            Assert.True(leaked.Length == 0, $"{module.GetName().Name} exposes {string.Join(", ", leaked)}");
        }
    }

    [Fact]
    public void Modules_do_not_depend_on_other_modules_internals()
    {
        foreach (var module in ModuleAssemblies)
        {
            var own = module.GetName().Name!["TasksTeams.".Length..];
            var forbidden = ModuleNames.Where(other => other != own).SelectMany(InternalsOf).ToArray();
            var result = Types.InAssembly(module)
                .That().AreClasses().Or().AreInterfaces()
                .ShouldNot().HaveDependencyOnAny(forbidden)
                .GetResult();
            Assert.True(result.IsSuccessful, $"{own}: {Failing(result)}");
        }
    }

    [Fact]
    public void Events_are_sealed_and_have_a_versioned_name()
    {
        var events = new[] { typeof(EntityChanged).Assembly, typeof(ITeamsApi).Assembly, typeof(TaskAssigned).Assembly }
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.IsClass && typeof(IIntegrationEvent).IsAssignableFrom(type))
            .ToArray();
        Assert.NotEmpty(events);
        foreach (var type in events)
        {
            Assert.True(type.IsSealed, $"{type.Name} must be sealed");
            var attribute = type.GetCustomAttribute<IntegrationEventAttribute>();
            Assert.True(attribute is not null, $"{type.Name} needs [IntegrationEvent(\"...\")]");
            Assert.Matches(@"^[a-z]+\.[a-z-]+\.v[0-9]+$", attribute!.Name);
        }
    }

    [Fact]
    public void Host_does_not_use_module_data_or_handlers()
    {
        var forbidden = ModuleNames.SelectMany(InternalsOf).ToArray();
        var result = Types.InAssembly(typeof(HealthEndpoint).Assembly)
            .That().AreClasses().Or().AreInterfaces()
            .ShouldNot().HaveDependencyOnAny(forbidden)
            .GetResult();
        Assert.True(result.IsSuccessful, Failing(result));
    }

    // The namespaces that hold a module's private parts. Nobody outside the module may depend on them.
    private static string[] InternalsOf(string module) =>
    [
        $"TasksTeams.{module}.Data",
        $"TasksTeams.{module}.Endpoints",
        $"TasksTeams.{module}.Handlers",
    ];

    private static string[] ProjectReferencesOf(Assembly assembly) =>
        assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => name.StartsWith("TasksTeams.", StringComparison.Ordinal))
            .ToArray();

    private static string Failing(TestResult result) =>
        "Failing types: " + string.Join(", ", result.FailingTypeNames ?? []);
}
