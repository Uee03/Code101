namespace TasksTeams.BuildingBlocks.Http;

public sealed record PageInfo(int Limit, string? NextCursor);

public sealed record Paged<T>(IReadOnlyList<T> Items, PageInfo Page);
