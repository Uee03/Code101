using System.Text.Json;
using TasksAccess = Code101.TasksService.Access;
using TeamsData = Code101.TeamsService.Data;

namespace Code101.ContractTests;

// The one synchronous call: tasks-service reads the answer of teams-service's internal membership endpoint.
// Same idea as the events: tasks-service owns the contract, teams-service's real response type must satisfy it.
public sealed class InternalCallContractTests
{
    private static readonly Guid Id = Guid.Parse("22222222-2222-4222-8222-222222222222");

    [Fact]
    public void The_membership_reply_of_teams_service_satisfies_tasks_service()
    {
        var contract = Contract.Load("tasks-service", "http.membership.json");
        // Minimal APIs write results with JsonSerializerDefaults.Web, the same options used here.
        var lead = JsonSerializer.Serialize(new TeamsData.MembershipReply(Id, "Platform", Id, "lead"), JsonSerializerOptions.Web);
        var stranger = JsonSerializer.Serialize(new TeamsData.MembershipReply(Id, "Platform", Id, null), JsonSerializerOptions.Web);

        Assert.Empty(contract.Check(lead));
        Assert.Empty(contract.Check(stranger));
        Assert.Equal("lead", JsonSerializer.Deserialize<TasksAccess.MembershipReply>(lead, JsonSerializerOptions.Web)!.Role);
        Assert.Null(JsonSerializer.Deserialize<TasksAccess.MembershipReply>(stranger, JsonSerializerOptions.Web)!.Role);
    }
}
