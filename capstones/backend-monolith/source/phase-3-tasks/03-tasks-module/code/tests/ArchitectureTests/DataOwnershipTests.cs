using System.Reflection;
using System.Text.RegularExpressions;
using TasksTeams.Identity;
using TasksTeams.Notifications;
using TasksTeams.Tasks;
using TasksTeams.Teams;

namespace TasksTeams.ArchitectureTests;

// Data ownership as tests: a module's SQL files may only name the module's own schema. Joins, views, triggers and
// foreign keys across schemas would make two modules one, whatever the C# says.
public sealed partial class DataOwnershipTests
{
    private static readonly Dictionary<string, Assembly> Modules = new()
    {
        ["identity"] = IdentityModule.Assembly,
        ["teams"] = TeamsModule.Assembly,
        ["tasks"] = TasksModule.Assembly,
        ["notifications"] = NotificationsModule.Assembly,
    };

    [Fact]
    public void Migrations_do_not_reference_other_schemas()
    {
        var offences = new List<string>();
        foreach (var (schema, assembly) in Modules)
        {
            foreach (var script in ScriptsOf(assembly))
            {
                foreach (Match match in OtherSchema().Matches(StripComments(script.Text)))
                {
                    if (match.Groups[1].Value != schema)
                    {
                        offences.Add($"{schema}: {script.Name} mentions {match.Value}");
                    }
                }
            }
        }
        Assert.True(offences.Count == 0, string.Join("; ", offences));
    }

    [Fact]
    public void Tables_are_created_in_the_modules_own_schema()
    {
        var offences = new List<string>();
        foreach (var (schema, assembly) in Modules)
        {
            foreach (var script in ScriptsOf(assembly))
            {
                foreach (Match match in CreateTable().Matches(StripComments(script.Text)))
                {
                    if (match.Groups[1].Value != schema)
                    {
                        offences.Add($"{schema}: {script.Name} creates {match.Groups[1].Value}.{match.Groups[2].Value}");
                    }
                }
            }
        }
        Assert.True(offences.Count == 0, string.Join("; ", offences));
    }

    private static IEnumerable<(string Name, string Text)> ScriptsOf(Assembly assembly)
    {
        foreach (var name in assembly.GetManifestResourceNames()
                     .Where(n => n.StartsWith("Migrations.", StringComparison.Ordinal) || n.StartsWith("Seed.", StringComparison.Ordinal)))
        {
            using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
            yield return (name, reader.ReadToEnd());
        }
    }

    private static string StripComments(string sql) => LineComment().Replace(sql, "");

    [GeneratedRegex(@"\b(identity|teams|tasks|notifications)\.")]
    private static partial Regex OtherSchema();

    [GeneratedRegex(@"CREATE TABLE (?:IF NOT EXISTS )?(\w+)\.(\w+)", RegexOptions.IgnoreCase)]
    private static partial Regex CreateTable();

    [GeneratedRegex("--.*$", RegexOptions.Multiline)]
    private static partial Regex LineComment();
}
