using System.Text.Json;
using System.Text.Json.Nodes;
using Pure.RelationalSchema.Abstractions.OpenAPI.Schema.Tests.Domain;
using Pure.RelationalSchema.Abstractions.Schema;

namespace Pure.RelationalSchema.Abstractions.OpenAPI.Schema.Tests;

/// <summary>
/// Checks the JSON that an application writes with the converters of
/// <c>Pure.RelationalSchema.Abstractions.Serialization.System</c> against the schemas of
/// its own OpenAPI document, for each naming policy: every object has exactly the
/// documented properties, and every value has the documented JSON type.
/// </summary>
public sealed record SerializationConformanceTests
{
    // Keyed by name, since xUnit cannot show delegates as theory data rows.
    private static readonly IReadOnlyDictionary<
        string,
        Action<JsonSerializerOptions>
    > Policies = new Dictionary<string, Action<JsonSerializerOptions>>
    {
        ["ASP.NET Core default"] = _ => { },
        ["none"] = options => options.PropertyNamingPolicy = null,
        ["snake_case"] = options =>
            options.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        ["custom"] = options => options.PropertyNamingPolicy = new PrefixedNamingPolicy(),
    };

    private static void Conforms(JsonNode? node, JsonNode schema, JsonNode components)
    {
        JsonNode resolved = schema["$ref"] is { } reference
            ? components[reference.GetValue<string>().Split('/')[^1]]!
            : schema;

        switch (resolved["type"]!.GetValue<string>())
        {
            case "object":
                JsonObject json = Assert.IsType<JsonObject>(node);
                JsonObject properties = resolved["properties"]!.AsObject();
                Assert.Equal(
                    properties.Select(property => property.Key).Order(),
                    json.Select(property => property.Key).Order()
                );

                foreach ((string name, JsonNode? value) in json)
                {
                    Conforms(value, properties[name]!, components);
                }

                break;
            case "array":
                foreach (JsonNode? item in Assert.IsType<JsonArray>(node))
                {
                    Conforms(item, resolved["items"]!, components);
                }

                break;
            case "string":
                Assert.Equal(JsonValueKind.String, node!.GetValueKind());
                break;
            case "boolean":
                Assert.Contains(
                    node!.GetValueKind(),
                    new[] { JsonValueKind.True, JsonValueKind.False }
                );
                break;
            default:
                Assert.Fail($"Unexpected schema type {resolved["type"]}.");
                break;
        }
    }

    [Theory]
    [InlineData("ASP.NET Core default")]
    [InlineData("none")]
    [InlineData("snake_case")]
    [InlineData("custom")]
    public async Task WrittenSchemaConformsToTheDocument(string policy)
    {
        OpenApiApplication application = new OpenApiApplication(
            () => SampleSchema.Value(),
            Policies[policy]
        );
        JsonObject document = await application.DocumentAsync();
        JsonNode components = document["components"]!["schemas"]!;

        Conforms(
            await application.ResponseAsync(),
            components[nameof(ISchema)]!,
            components
        );
    }

    [Fact]
    public async Task DefaultApplicationWritesCamelCase()
    {
        JsonNode schema = await new OpenApiApplication(() =>
            SampleSchema.Value()
        ).ResponseAsync();

        Assert.Equal(
            ["name", "tables", "foreignKeys"],
            schema.AsObject().Select(property => property.Key)
        );
        Assert.Equal(
            ["isUnique", "columns"],
            schema["tables"]![0]!["indexes"]![0]!
                .AsObject()
                .Select(property => property.Key)
        );
    }

    [Fact]
    public async Task ApplicationWithoutPolicyWritesPascalCase()
    {
        JsonNode schema = await new OpenApiApplication(
            () => SampleSchema.Value(),
            options => options.PropertyNamingPolicy = null
        ).ResponseAsync();

        Assert.Equal(
            ["Name", "Tables", "ForeignKeys"],
            schema.AsObject().Select(property => property.Key)
        );
    }

    [Fact]
    public async Task SchemaWithoutTheDocumentedPropertiesDoesNotConform()
    {
        JsonNode components = (
            await new OpenApiApplication(
                () => SampleSchema.Value(),
                options => options.PropertyNamingPolicy = null
            ).DocumentAsync()
        )["components"]!["schemas"]!;
        JsonNode written = await new OpenApiApplication(() =>
            SampleSchema.Value()
        ).ResponseAsync();

        _ = Assert.ThrowsAny<Exception>(() =>
            Conforms(written, components[nameof(ISchema)]!, components)
        );
    }
}
