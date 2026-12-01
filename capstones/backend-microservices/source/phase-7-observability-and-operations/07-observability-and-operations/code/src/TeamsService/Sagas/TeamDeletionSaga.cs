using System.Diagnostics.Metrics;

namespace Code101.TeamsService.Sagas;

public static class SagaStates
{
    public const string Holding = "holding";
    public const string Completed = "completed";
    public const string Compensated = "compensated";
}

// One row per team deletion: the visible state of the saga. It mirrors team_deletion_sagas in db/teams.sql.
// There is no foreign key to teams: once the saga is completed the team row is gone, and the saga row stays as the record.
public sealed class TeamDeletionSaga
{
    public Guid Id { get; set; }
    public Guid TeamId { get; set; }
    public string TeamName { get; set; } = "";
    public Guid RequestedBy { get; set; }
    public string State { get; set; } = SagaStates.Holding;
    public string? Reason { get; set; }
    public int? ProjectCount { get; set; }
    public int? TaskCount { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset DeadlineAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
}

public sealed record SagaDto(Guid Id, Guid TeamId, string TeamName, Guid RequestedBy, string State, string? Reason,
    int? ProjectCount, int? TaskCount, DateTimeOffset StartedAt, DateTimeOffset DeadlineAt, DateTimeOffset? FinishedAt);

public static class SagaProjections
{
    public static readonly System.Linq.Expressions.Expression<Func<TeamDeletionSaga, SagaDto>> ToSaga = s => new SagaDto(
        s.Id, s.TeamId, s.TeamName, s.RequestedBy, s.State, s.Reason, s.ProjectCount, s.TaskCount, s.StartedAt, s.DeadlineAt, s.FinishedAt);
}

// Saga:DeadlineSeconds is how long tasks-service has to answer before the saga is compensated. Saga:SweepSeconds is how often
// the worker looks for sagas that ran out of time.
public sealed class SagaOptions
{
    public int DeadlineSeconds { get; init; } = 120;
    public int SweepSeconds { get; init; } = 5;
}

public static class SagaTelemetry
{
    private static readonly Meter Meter = new("Code101.Teams");

    // result is "completed" or "compensated": a rising "compensated" count means a downstream service is failing.
    public static readonly Counter<long> Finished = Meter.CreateCounter<long>("saga.finished");
}
