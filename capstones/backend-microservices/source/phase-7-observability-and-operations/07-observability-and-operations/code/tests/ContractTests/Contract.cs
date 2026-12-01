using System.Text.Json;

namespace Code101.ContractTests;

// A consumer-owned contract: the fields (and their JSON types) that ONE consumer reads from ONE message.
// The file lives under contracts/<consumer>/. The consumer writes it; the provider's build checks it.
// Types: string, uuid, int, uuid[]; a trailing ? also allows null (for example string?).
public sealed record Contract(string Consumer, string Provider, string Message, IReadOnlyDictionary<string, string> Fields)
{
    public static Contract Load(string consumer, string file)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "contracts", consumer, file);
        return JsonSerializer.Deserialize<Contract>(File.ReadAllText(path), JsonSerializerOptions.Web)
               ?? throw new InvalidOperationException($"{path} is empty.");
    }

    // One line per problem; an empty list means the payload satisfies the contract.
    // Fields the contract does not mention are fine: a consumer must tolerate additions.
    public IReadOnlyList<string> Check(string payloadJson)
    {
        using var document = JsonDocument.Parse(payloadJson);
        var problems = new List<string>();
        foreach (var (name, type) in Fields)
        {
            if (!document.RootElement.TryGetProperty(name, out var value))
            {
                problems.Add($"{Message}: the field '{name}' is missing");
            }
            else if (!Matches(value, type))
            {
                problems.Add($"{Message}: the field '{name}' is {value.ValueKind}, the contract says {type}");
            }
        }
        return problems;
    }

    private static bool Matches(JsonElement value, string type)
    {
        if (type.EndsWith('?') && value.ValueKind == JsonValueKind.Null)
        {
            return true;
        }
        return type.TrimEnd('?') switch
        {
            "string" => value.ValueKind == JsonValueKind.String,
            "uuid" => IsUuid(value),
            "int" => value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out _),
            "uuid[]" => value.ValueKind == JsonValueKind.Array && value.EnumerateArray().All(IsUuid),
            _ => throw new InvalidOperationException($"The contract type '{type}' is not known."),
        };
    }

    private static bool IsUuid(JsonElement value) => value.ValueKind == JsonValueKind.String && Guid.TryParse(value.GetString(), out _);
}
