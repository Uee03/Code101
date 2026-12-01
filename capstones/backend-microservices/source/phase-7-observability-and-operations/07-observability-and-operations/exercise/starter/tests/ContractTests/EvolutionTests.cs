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

    // TODO 1: a producer ADDS an optional field "region" to team.deleted.
    // Add the field to the JSON from TeamDeletedPayload(), then assert that notifications-service's contract (contracts/notifications-service/team.deleted.json)
    // still has no problem, and that NotificationsRead.TeamDeletedEvent can still be read from the changed JSON with the same Name.
    [Fact]
    public void A_new_optional_field_does_not_break_the_consumer()
    {
    }

    // TODO 2: a producer RENAMES the field "name" to "teamName" in team.deleted.
    // Make that change in the JSON (remove "name", add "teamName" with the same value) and assert that the contract now reports exactly one problem
    // and that the problem names the field "name". This is the test that stops a rename from reaching production.
    [Fact]
    public void A_renamed_field_is_caught_before_release()
    {
    }
}
