using System.Reflection;
using System.Text.Json;
using FromTasks = Code101.TasksService.Messaging;
using FromTeams = Code101.TeamsService.Messaging;
using NotificationsRead = Code101.NotificationsService.Messaging;
using TasksRead = Code101.TasksService.Messaging;
using TeamsRead = Code101.TeamsService.Sagas;

namespace Code101.ContractTests;

// For every message a consumer reads: the real payload record of the producer, serialized exactly as Kit's Emit does it,
// must satisfy the contract file the consumer owns; and the consumer's own record must have a property for every field it lists.
public sealed class EventContractTests
{
    private static readonly Guid Id = Guid.Parse("11111111-1111-4111-8111-111111111111");

    // consumer, contract file, a sample of the producer's payload, the consumer's own record
    public static TheoryData<string, string, object, Type> Cases => new()
    {
        { "tasks-service", "team.created.json", new FromTeams.TeamCreated(Id, "Platform", Id), typeof(TasksRead.TeamCreatedEvent) },
        { "tasks-service", "member.upserted.json", new FromTeams.MemberUpserted(Id, "Platform", Id, "lead", Id), typeof(TasksRead.MemberUpsertedEvent) },
        { "tasks-service", "member.removed.json", new FromTeams.MemberRemoved(Id, Id), typeof(TasksRead.MemberRemovedEvent) },
        { "tasks-service", "team.deletion-requested.json", new FromTeams.TeamDeletionRequested(Id, Id, Id), typeof(TasksRead.DeletionRequestedEvent) },
        { "tasks-service", "team.deleted.json", new FromTeams.TeamDeleted(Id, Id, "Platform", Id, [Id]), typeof(TasksRead.TeamDeletedEvent) },
        { "tasks-service", "team.deletion-cancelled.json", new FromTeams.TeamDeletionCancelled(Id, Id, "Platform", Id, "timeout"), typeof(TasksRead.DeletionCancelledEvent) },
        { "notifications-service", "member.upserted.json", new FromTeams.MemberUpserted(Id, "Platform", Id, "lead", Id), typeof(NotificationsRead.MemberUpsertedEvent) },
        { "notifications-service", "task.assigned.json", new FromTasks.TaskAssigned(Id, Id, Id, "Write docs", Id, Id), typeof(NotificationsRead.TaskAssignedEvent) },
        { "notifications-service", "task.completed.json", new FromTasks.TaskCompleted(Id, Id, Id, "Write docs", Id, Id), typeof(NotificationsRead.TaskCompletedEvent) },
        { "notifications-service", "team.deleted.json", new FromTeams.TeamDeleted(Id, Id, "Platform", Id, [Id, Id]), typeof(NotificationsRead.TeamDeletedEvent) },
        { "notifications-service", "team.deletion-cancelled.json", new FromTeams.TeamDeletionCancelled(Id, Id, "Platform", Id, "timeout"), typeof(NotificationsRead.TeamDeletionCancelledEvent) },
        { "teams-service", "team.content-held.json", new FromTasks.TeamContentHeld(Id, Id, 2, 5), typeof(TeamsRead.ContentHeldEvent) },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void The_producer_payload_satisfies_the_contract_of_the_consumer(string consumer, string file, object sample, Type consumerRecord)
    {
        var contract = Contract.Load(consumer, file);
        var json = JsonSerializer.Serialize(sample, JsonSerializerOptions.Web);

        Assert.Empty(contract.Check(json));
        Assert.NotNull(JsonSerializer.Deserialize(json, consumerRecord, JsonSerializerOptions.Web));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void The_contract_lists_only_fields_the_consumer_record_has(string consumer, string file, object sample, Type consumerRecord)
    {
        var contract = Contract.Load(consumer, file);
        var flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase;

        foreach (var field in contract.Fields.Keys)
        {
            Assert.True(consumerRecord.GetProperty(field, flags) is not null,
                $"{consumer} lists '{field}' for {contract.Message}, but {consumerRecord.Name} has no such property.");
        }
    }

    [Fact]
    public void Every_contract_file_is_covered_by_a_case()
    {
        var covered = Cases.Select(c => $"{c[0]}/{c[1]}").ToHashSet();
        var files = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "contracts"), "*.json", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(Path.Combine(AppContext.BaseDirectory, "contracts"), path).Replace('\\', '/'))
            .Where(path => !path.StartsWith("tasks-service/http."));

        Assert.Empty(files.Except(covered));
    }
}
