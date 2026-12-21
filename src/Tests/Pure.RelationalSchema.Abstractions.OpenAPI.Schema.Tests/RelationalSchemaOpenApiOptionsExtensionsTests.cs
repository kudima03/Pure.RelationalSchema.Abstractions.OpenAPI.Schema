using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.Abstractions.ForeignKey;
using Pure.RelationalSchema.Abstractions.Index;
using Pure.RelationalSchema.Abstractions.Schema;
using Pure.RelationalSchema.Abstractions.Table;
using IRows = Pure.RelationalSchema.Abstractions.OpenAPI.Schema.Tests.Domain.IRows;
using PrefixedNamingPolicy = Pure.RelationalSchema.Abstractions.OpenAPI.Schema.Tests.Domain.PrefixedNamingPolicy;
using RowsSchemaTransformer = Pure.RelationalSchema.Abstractions.OpenAPI.Schema.Tests.Domain.RowsSchemaTransformer;

namespace Pure.RelationalSchema.Abstractions.OpenAPI.Schema.Tests;

/// <summary>
/// The OpenAPI documents of an in-memory application set up as the README tells, with
/// <see cref="RelationalSchemaOpenApiOptionsExtensions.AddRelationalSchema"/> and without.
/// </summary>
public sealed record RelationalSchemaOpenApiOptionsExtensionsTests
{
    private static async Task<JsonNode> Schemas(OpenApiApplication application)
    {
        return (await application.DocumentAsync())["components"]!["schemas"]!;
    }

    private static async Task<JsonNode> Body(OpenApiApplication application)
    {
        return (await application.DocumentAsync())["paths"]!["/request"]!["post"]![
            "requestBody"
        ]!["content"]!["application/json"]!["schema"]!;
    }

    private static string Reference(JsonNode schema)
    {
        return schema["$ref"]!.GetValue<string>();
    }

    private static string[] Properties(JsonNode schemas, string component)
    {
        return [.. schemas[component]!["properties"]!.AsObject().Select(p => p.Key)];
    }

    [Fact]
    public async Task GeneratedDocumentWithConvertersDescribesNothing()
    {
        JsonNode schemas = await Schemas(
            new OpenApiApplication(
                ([FromBody] ISchema schema) => Results.Ok(),
                _ => { },
                _ => { }
            )
        );

        Assert.Equal("{}", schemas[nameof(ISchema)]!.ToJsonString());
        _ = Assert.Single(schemas.AsObject());
    }

    [Fact]
    public async Task SchemaBringsAllComponents()
    {
        JsonNode schemas = await Schemas(
            new OpenApiApplication(([FromBody] ISchema schema) => Results.Ok())
        );
        JsonNode expected = JsonNode.Parse(
            await File.ReadAllTextAsync("Expected/Components.json")
        )!;

        Assert.True(JsonNode.DeepEquals(expected, schemas), schemas.ToString());
    }

    [Fact]
    public async Task ResponseIsDescribed()
    {
        JsonObject document = await new OpenApiApplication(() =>
            SampleSchema.Value()
        ).DocumentAsync();

        Assert.Equal(
            "#/components/schemas/ISchema",
            Reference(
                document["paths"]!["/request"]!["post"]!["responses"]!["200"]![
                    "content"
                ]!["application/json"]!["schema"]!
            )
        );
        Assert.True(
            JsonNode.DeepEquals(
                JsonNode.Parse(await File.ReadAllTextAsync("Expected/Components.json")),
                document["components"]!["schemas"]
            )
        );
    }

    [Fact]
    public async Task ColumnBringsOnlyItself()
    {
        JsonNode schemas = await Schemas(
            new OpenApiApplication(([FromBody] IColumn column) => Results.Ok())
        );

        Assert.Equal([nameof(IColumn)], schemas.AsObject().Select(p => p.Key));
        Assert.Equal(["name", "type"], Properties(schemas, nameof(IColumn)));
    }

    [Fact]
    public async Task ForeignKeyBringsTablesIndexesAndColumns()
    {
        JsonNode schemas = await Schemas(
            new OpenApiApplication(([FromBody] IForeignKey key) => Results.Ok())
        );

        Assert.Equal(
            [nameof(IColumn), nameof(IForeignKey), nameof(IIndex), nameof(ITable)],
            schemas.AsObject().Select(p => p.Key).Order()
        );
    }

    [Theory]
    [InlineData("ASP.NET Core default", "name", "isUnique", "foreignKeys")]
    [InlineData("none", "Name", "IsUnique", "ForeignKeys")]
    [InlineData("snake_case", "name", "is_unique", "foreign_keys")]
    [InlineData("custom", "pure_NAME", "pure_ISUNIQUE", "pure_FOREIGNKEYS")]
    public async Task PropertyNamesFollowTheNamingPolicy(
        string policy,
        string name,
        string isUnique,
        string foreignKeys
    )
    {
        JsonNamingPolicy? naming = policy switch
        {
            "ASP.NET Core default" => JsonNamingPolicy.CamelCase,
            "none" => null,
            "snake_case" => JsonNamingPolicy.SnakeCaseLower,
            _ => new PrefixedNamingPolicy(),
        };
        JsonNode schemas = await Schemas(
            new OpenApiApplication(
                ([FromBody] ISchema schema) => Results.Ok(),
                options =>
                {
                    if (policy != "ASP.NET Core default")
                    {
                        options.PropertyNamingPolicy = naming;
                    }
                }
            )
        );

        Assert.Contains(name, Properties(schemas, nameof(ISchema)));
        Assert.Contains(isUnique, Properties(schemas, nameof(IIndex)));
        Assert.Contains(foreignKeys, Properties(schemas, nameof(ISchema)));
    }

    [Fact]
    public async Task ArrayItemsReferenceTheComponent()
    {
        JsonNode body = await Body(
            new OpenApiApplication(([FromBody] IColumn[] columns) => Results.Ok())
        );

        Assert.Equal("array", body["type"]!.GetValue<string>());
        Assert.Equal("#/components/schemas/IColumn", Reference(body["items"]!));
    }

    [Fact]
    public async Task ListItemsReferenceTheComponent()
    {
        JsonNode body = await Body(
            new OpenApiApplication(([FromBody] List<IIndex> indexes) => Results.Ok())
        );

        Assert.Equal("#/components/schemas/IIndex", Reference(body["items"]!));
    }

    [Fact]
    public async Task EnumerableItemsReferenceTheComponent()
    {
        JsonNode body = await Body(
            new OpenApiApplication(
                ([FromBody] IReadOnlyList<IForeignKey> keys) => Results.Ok()
            )
        );

        Assert.Equal("#/components/schemas/IForeignKey", Reference(body["items"]!));
    }

    [Fact]
    public async Task DictionaryValuesReferenceTheComponent()
    {
        JsonNode body = await Body(
            new OpenApiApplication(
                ([FromBody] Dictionary<string, ITable> tables) => Results.Ok()
            )
        );

        Assert.Equal("object", body["type"]!.GetValue<string>());
        Assert.Null(body["items"]);
        Assert.Equal(
            "#/components/schemas/ITable",
            Reference(body["additionalProperties"]!)
        );
    }

    [Fact]
    public async Task ArrayOfSchemasReferencesTheComponent()
    {
        JsonNode body = await Body(
            new OpenApiApplication(([FromBody] ISchema[] schemas) => Results.Ok())
        );

        Assert.Equal("#/components/schemas/ISchema", Reference(body["items"]!));
    }

    [Fact]
    public async Task GeneratedDocumentWithConvertersLeavesArrayItemsUntyped()
    {
        JsonNode body = await Body(
            new OpenApiApplication(
                ([FromBody] IColumn[] columns) => Results.Ok(),
                _ => { },
                _ => { }
            )
        );

        Assert.Null(body["items"]);
    }

    [Fact]
    public async Task OtherCollectionsAreLeftAsTheyAre()
    {
        Delegate handler = ([FromBody] Dictionary<string, string[]> names) =>
            Results.Ok();

        JsonNode transformed = await Body(new OpenApiApplication(handler));

        Assert.True(
            JsonNode.DeepEquals(
                await Body(new OpenApiApplication(handler, _ => { }, _ => { })),
                transformed
            ),
            transformed.ToString()
        );
    }

    [Fact]
    public async Task AddingTwiceGivesTheSameDocument()
    {
        JsonNode schemas = await Schemas(
            new OpenApiApplication(
                ([FromBody] ISchema schema) => Results.Ok(),
                _ => { },
                options => options.AddRelationalSchema().AddRelationalSchema()
            )
        );

        Assert.True(
            JsonNode.DeepEquals(
                JsonNode.Parse(await File.ReadAllTextAsync("Expected/Components.json")),
                schemas
            )
        );
    }

    [Fact]
    public Task ReturnsTheSameOptions()
    {
        OpenApiOptions options = new OpenApiOptions();

        Assert.Same(options, options.AddRelationalSchema());
        return Task.CompletedTask;
    }

    [Fact]
    public async Task ComponentsAreNamedByTheApplication()
    {
        JsonNode schemas = await Schemas(
            new OpenApiApplication(
                ([FromBody] ITable table) => Results.Ok(),
                _ => { },
                options =>
                {
                    _ = options.AddRelationalSchema();
                    options.CreateSchemaReferenceId = type =>
                        type.Type == typeof(IColumn)
                            ? "RelationalColumn"
                            : OpenApiOptions.CreateDefaultSchemaReferenceId(type);
                }
            )
        );

        Assert.Equal(
            ["IIndex", "ITable", "RelationalColumn"],
            schemas.AsObject().Select(p => p.Key).Order()
        );
        Assert.Equal(
            "#/components/schemas/RelationalColumn",
            Reference(schemas[nameof(ITable)]!["properties"]!["columns"]!["items"]!)
        );
    }

    [Fact]
    public async Task SchemaOfAnotherPackageReferencesTheComponents()
    {
        JsonNode schemas = await Schemas(
            new OpenApiApplication(
                ([FromBody] IRows rows) => Results.Ok(),
                _ => { },
                options =>
                    options
                        .AddRelationalSchema()
                        .AddSchemaTransformer(new RowsSchemaTransformer())
            )
        );

        Assert.Equal(
            "#/components/schemas/ITable",
            Reference(schemas[nameof(IRows)]!["properties"]!["table"]!)
        );
        Assert.Equal(["name", "columns", "indexes"], Properties(schemas, nameof(ITable)));
        Assert.Equal(["name", "type"], Properties(schemas, nameof(IColumn)));
    }
}
