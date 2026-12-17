using System.Text.Json.Serialization;
using JsonApiToolkit.Attributes;

namespace JsonApiToolkit.TypeGen.Tests;

/// <summary>
/// Fixture covering nullable reference types, nullable value types, primitive
/// collections, FK scalars, to-one/to-many relationships, and unmapped targets.
/// </summary>
[JsonApiResource("widgets")]
public class Widget
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public DateTime? RetiredAt { get; set; }
    public List<string> Tags { get; set; } = [];
    public int OwnerId { get; set; }
    public Owner? Owner { get; set; }
    public List<Part> Parts { get; set; } = [];
    public UnmappedThing? Extra { get; set; }
}

[JsonApiResource("owners")]
public class Owner
{
    public int Id { get; set; }
    public required string Name { get; set; }
}

[JsonApiResource("parts")]
public class Part
{
    public int Id { get; set; }
    public required string Sku { get; set; }
}

public class UnmappedThing
{
    public int Id { get; set; }
}

public enum PlainStatus
{
    Active,
    Archived,
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ConfirmedStatus
{
    Active,
    Archived,
}

[JsonApiResource("gadgets")]
public class Gadget
{
    public int Id { get; set; }
    public required string Name { get; set; }

    // No converter anywhere: string conversion is unconfirmed, should warn.
    public PlainStatus Status { get; set; }

    // Converter on the enum type itself: confirmed, no warning.
    public ConfirmedStatus TypeConfirmedStatus { get; set; }

    // Converter on the property itself: confirmed, no warning.
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public PlainStatus PropertyConfirmedStatus { get; set; }
}

public class TypeScriptEmitterTests
{
    [Fact]
    public void Generate_maps_attributes_and_relationships_and_skips_unmapped_types()
    {
        var resources = new (Type Type, string WireType)[]
        {
            (typeof(Widget), "widgets"),
            (typeof(Owner), "owners"),
            (typeof(Part), "parts"),
        };

        var ts = TypeScriptEmitter.Generate(resources, "@intility/json-api-client");

        Assert.Contains(
            "import type { JsonApiResourceDescriptor } from \"@intility/json-api-client\";",
            ts
        );
        Assert.Contains("description: string | null;", ts);
        Assert.Contains("retiredAt: string | null;", ts);
        Assert.Contains("tags: string[];", ts);
        Assert.Contains("ownerId: number;", ts);
        Assert.Contains("owner: Owner | null;", ts);
        Assert.Contains("parts: Part[];", ts);

        Assert.Contains("export const Widget: JsonApiResourceDescriptor<Widget> = {", ts);
        Assert.Contains("  type: \"widgets\",", ts);
        Assert.Contains(
            "  attributes: [\"name\", \"description\", \"retiredAt\", \"tags\", \"ownerId\"],",
            ts
        );
        Assert.Contains("  toOne: [\"owner\"],", ts);
        Assert.Contains("  toMany: [\"parts\"],", ts);

        // UnmappedThing has no [JsonApiResource]: the property is dropped, not guessed at.
        Assert.DoesNotContain("extra", ts);
        Assert.DoesNotContain("UnmappedThing", ts);
    }

    [Fact]
    public void Generate_maps_enums_to_string_unions_and_warns_when_unconfirmed()
    {
        var resources = new (Type Type, string WireType)[] { (typeof(Gadget), "gadgets") };

        var originalError = Console.Error;
        using var captured = new StringWriter();
        Console.SetError(captured);
        string ts;
        try
        {
            ts = TypeScriptEmitter.Generate(resources, "@intility/json-api-client");
        }
        finally
        {
            Console.SetError(originalError);
        }

        // All three enum properties map the same way regardless of confirmation.
        Assert.Contains("status: \"Active\" | \"Archived\";", ts);
        Assert.Contains("typeConfirmedStatus: \"Active\" | \"Archived\";", ts);
        Assert.Contains("propertyConfirmedStatus: \"Active\" | \"Archived\";", ts);

        string warnings = captured.ToString();
        Assert.Contains("Gadget.Status is enum PlainStatus", warnings);
        Assert.DoesNotContain("TypeConfirmedStatus", warnings);
        Assert.DoesNotContain("PropertyConfirmedStatus", warnings);
    }
}
