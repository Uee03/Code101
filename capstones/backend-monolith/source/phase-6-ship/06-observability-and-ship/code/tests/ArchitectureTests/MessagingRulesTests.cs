using System.Reflection;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Identity;
using TasksTeams.Notifications;
using TasksTeams.SharedKernel;
using TasksTeams.Tasks;
using TasksTeams.Tasks.Contracts;
using TasksTeams.Teams;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.ArchitectureTests;

// Messaging rules as tests: handlers are idempotent by construction, and nothing is published into the void.
public sealed class MessagingRulesTests
{
    private static readonly Assembly[] ModuleAssemblies =
    [
        IdentityModule.Assembly,
        TeamsModule.Assembly,
        TasksModule.Assembly,
        NotificationsModule.Assembly,
    ];

    [Fact]
    public void Every_handler_derives_from_InboxHandler()
    {
        var offenders = HandlerTypes().Where(type => !DerivesFromInbox(type)).Select(type => type.FullName).ToArray();
        Assert.True(offenders.Length == 0, $"Handlers without the inbox: {string.Join(", ", offenders)}");
    }

    [Fact]
    public void Every_event_has_at_least_one_handler()
    {
        var handled = HandlerTypes().Where(DerivesFromInbox).Select(type => EventTypeOf(type)).ToHashSet();
        var events = new[] { typeof(EntityChanged).Assembly, typeof(ITeamsApi).Assembly, typeof(TaskAssigned).Assembly }
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.IsClass && typeof(IIntegrationEvent).IsAssignableFrom(type))
            .ToArray();
        var unhandled = events.Where(type => !handled.Contains(type)).Select(type => type.Name).ToArray();
        Assert.True(unhandled.Length == 0, $"Events nobody handles: {string.Join(", ", unhandled)}");
    }

    private static IEnumerable<Type> HandlerTypes() =>
        ModuleAssemblies.SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.Namespace is not null && type.Namespace.EndsWith(".Handlers", StringComparison.Ordinal) && !type.IsAbstract && !type.IsNested);

    private static bool DerivesFromInbox(Type type) =>
        type.BaseType is { IsGenericType: true } baseType && baseType.GetGenericTypeDefinition() == typeof(InboxHandler<,>);

    private static Type EventTypeOf(Type handler) => handler.BaseType!.GetGenericArguments()[0];
}
