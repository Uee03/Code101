using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Npgsql;

namespace TasksTeams.BuildingBlocks.Data;

// One module's migrations: the schema the module owns and the assembly whose embedded resources hold its SQL files.
public sealed record ModuleMigrations(string Schema, Assembly Assembly);

public sealed class DatabaseOptions
{
    public bool RunMigrations { get; init; }
    public bool Seed { get; init; }
}

// Applies every module's SQL files at start-up, with the admin connection (ConnectionStrings:Migrations).
// Files are embedded resources named "Migrations.V001_init.sql" and "Seed.S001_demo.sql"; each runs once, in name order,
// and is recorded in migrations.history. Seed files run only when Database:Seed is true.
public sealed partial class SqlMigrator(IEnumerable<ModuleMigrations> modules, IOptions<DatabaseOptions> options,
    IConfiguration configuration, ILogger<SqlMigrator> logger) : IHostedService
{
    private const long LockKey = 727001;

    public async Task StartAsync(CancellationToken ct)
    {
        if (!options.Value.RunMigrations)
        {
            logger.LogInformation("Migrations are off (Database:RunMigrations is false).");
            return;
        }
        var connectionString = configuration.GetConnectionString("Migrations")
            ?? throw new InvalidOperationException("ConnectionStrings:Migrations is required when Database:RunMigrations is true.");
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(ct);
        // One application instance migrates at a time; the others wait here.
        await ExecuteAsync(connection, null, $"SELECT pg_advisory_lock({LockKey})", ct);
        try
        {
            await ExecuteAsync(connection, null,
                """
                CREATE SCHEMA IF NOT EXISTS migrations;
                CREATE TABLE IF NOT EXISTS migrations.history (
                    module text NOT NULL, version text NOT NULL, applied_at timestamptz NOT NULL DEFAULT now(),
                    PRIMARY KEY (module, version))
                """, ct);
            foreach (var module in modules)
            {
                await MigrateAsync(connection, module, ct);
            }
        }
        finally
        {
            await ExecuteAsync(connection, null, $"SELECT pg_advisory_unlock({LockKey})", ct);
        }
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;

    private async Task MigrateAsync(NpgsqlConnection connection, ModuleMigrations module, CancellationToken ct)
    {
        // The schema name is written in our own code, but it ends up in SQL text, so it is checked anyway.
        if (!SchemaName().IsMatch(module.Schema))
        {
            throw new InvalidOperationException($"'{module.Schema}' is not a valid schema name.");
        }
        await ExecuteAsync(connection, null, $"CREATE SCHEMA IF NOT EXISTS {module.Schema}", ct);
        var applied = await AppliedAsync(connection, module.Schema, ct);
        var scripts = module.Assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith("Migrations.", StringComparison.Ordinal)
                           || (options.Value.Seed && name.StartsWith("Seed.", StringComparison.Ordinal)))
            .Order(StringComparer.Ordinal);
        foreach (var script in scripts)
        {
            if (applied.Contains(script))
            {
                continue;
            }
            await using var transaction = await connection.BeginTransactionAsync(ct);
            await ExecuteAsync(connection, transaction, ReadScript(module.Assembly, script), ct);
            await using var record = new NpgsqlCommand(
                "INSERT INTO migrations.history (module, version) VALUES (@m, @v)", connection, transaction);
            record.Parameters.AddWithValue("m", module.Schema);
            record.Parameters.AddWithValue("v", script);
            await record.ExecuteNonQueryAsync(ct);
            await transaction.CommitAsync(ct);
            logger.LogInformation("Applied {Schema} {Script}", module.Schema, script);
        }
    }

    private static async Task<HashSet<string>> AppliedAsync(NpgsqlConnection connection, string schema, CancellationToken ct)
    {
        await using var command = new NpgsqlCommand("SELECT version FROM migrations.history WHERE module = @m", connection);
        command.Parameters.AddWithValue("m", schema);
        var applied = new HashSet<string>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            applied.Add(reader.GetString(0));
        }
        return applied;
    }

    private static string ReadScript(Assembly assembly, string name)
    {
        using var stream = assembly.GetManifestResourceStream(name)
                           ?? throw new InvalidOperationException($"The embedded script {name} was not found.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static async Task ExecuteAsync(NpgsqlConnection connection, NpgsqlTransaction? transaction, string sql,
        CancellationToken ct)
    {
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        await command.ExecuteNonQueryAsync(ct);
    }

    [GeneratedRegex("^[a-z][a-z_]{0,30}$")]
    private static partial Regex SchemaName();
}
