namespace Code101.ContractTests;

// The checker itself must notice what it is built to notice, otherwise a green test means nothing.
public sealed class ContractCheckerTests
{
    private static readonly Contract Sample = new("a-consumer", "a-provider", "thing.happened",
        new Dictionary<string, string> { ["id"] = "uuid", ["name"] = "string", ["count"] = "int", ["note"] = "string?" });

    private static string Payload(string id = "33333333-3333-4333-8333-333333333333", string name = "\"x\"", string count = "3", string note = "null") =>
        $$"""{"id":"{{id}}","name":{{name}},"count":{{count}},"note":{{note}},"somethingNew":true}""";

    [Fact]
    public void A_payload_that_matches_passes_and_extra_fields_are_tolerated() =>
        Assert.Empty(Sample.Check(Payload()));

    [Fact]
    public void A_missing_field_is_reported()
    {
        var withoutName = Payload().Replace("\"name\":\"x\",", "");

        var problem = Assert.Single(Sample.Check(withoutName));
        Assert.Contains("'name'", problem);
        Assert.Contains("missing", problem);
    }

    [Theory]
    [InlineData("not-a-uuid", "\"x\"", "3")]
    [InlineData("33333333-3333-4333-8333-333333333333", "5", "3")]
    [InlineData("33333333-3333-4333-8333-333333333333", "\"x\"", "\"3\"")]
    [InlineData("33333333-3333-4333-8333-333333333333", "\"x\"", "3.5")]
    public void A_field_of_the_wrong_type_is_reported(string id, string name, string count) =>
        Assert.Single(Sample.Check(Payload(id, name, count)));

    [Fact]
    public void A_contract_with_an_unknown_type_fails_loudly()
    {
        var broken = Sample with { Fields = new Dictionary<string, string> { ["id"] = "guid" } };

        Assert.Throws<InvalidOperationException>(() => broken.Check(Payload()));
    }
}
