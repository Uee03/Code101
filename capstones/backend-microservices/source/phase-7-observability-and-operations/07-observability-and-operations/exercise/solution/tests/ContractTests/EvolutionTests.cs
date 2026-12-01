using System.Text.Json;
using System.Text.Json.Nodes;
using FromTeams = Code101.TeamsService.Messaging;
using NotificationsRead = Code101.NotificationsService.Messaging;

namespace Code101.ContractTests;

// How a message may evolve. The producer's real payload is turned into JSON, changed the way a later release might change it,
// and then read by the consumer's contract and the consumer's own record.
public sealed class EvolutionTests
{
    private static readonly Guid Id = Guid.Parse("44444444-4444-4444-8444-444444444444");

    private static JsonObject TeamDeletedPayload() =>
        JsonSerializer.SerializeToNode(new FromTeams.TeamDeleted(Id, Id, "Platform", Id, [Id]), JsonSerializerOptions.Web)!.AsObject();

    [Fact]
    public void A_new_optional_field_does_not_break_the_consumer()
    {
        var payload = TeamDeletedPayload();
        payload["region"] = "eu";
        var json = payload.ToJsonString();

        Assert.Empty(Contract.Load("notifications-service", "team.deleted.json").Check(json));
        var read = JsonSerializer.Deserialize<NotificationsRead.TeamDeletedEvent>(json, JsonSerializerOptions.Web);
        Assert.Equal("Platform", read!.Name);
    }

    [Fact]
    public void A_renamed_field_is_caught_before_release()
    {
        var payload = TeamDeletedPayload();
        var name = payload["name"];
        payload.Remove("name");
        payload["teamName"] = name;

        var problem = Assert.Single(Contract.Load("notifications-service", "team.deleted.json").Check(payload.ToJsonString()));
        Assert.Contains("'name'", problem);
    }
}
