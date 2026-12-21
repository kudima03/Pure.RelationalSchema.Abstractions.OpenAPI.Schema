using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Pure.RelationalSchema.Abstractions.OpenAPI.Schema.Tests.Domain;

namespace Pure.RelationalSchema.Abstractions.OpenAPI.Schema.Tests;

/// <summary>
/// An application's own type with the short name of a relational schema type, alone in a
/// document and together with it. ASP.NET Core names a component after the short name
/// and keeps one component per name: that of the type it meets first.
/// </summary>
public sealed record SameNameTypesTests
{
    private static async Task<JsonNode> Generated(Delegate handler)
    {
        return Schemas(
            await new OpenApiApplication(handler, _ => { }, _ => { }).DocumentAsync()
        );
    }

    private static async Task<JsonNode> Transformed(Delegate handler)
    {
        return Schemas(await new OpenApiApplication(handler).DocumentAsync());
    }

    private static async Task<JsonNode> ExpectedTable()
    {
        return JsonNode.Parse(await File.ReadAllTextAsync("Expected/Components.json"))![
            "ITable"
        ]!;
    }

    private static JsonNode Schemas(JsonObject document)
    {
        return document["components"]!["schemas"]!;
    }

    private static string Reference(JsonNode schemas, string component, string property)
    {
        return schemas[component]!["properties"]![property]!["$ref"]!.GetValue<string>();
    }

    [Fact]
    public async Task OwnTypeIsLeftAsItIs()
    {
        Delegate handler = ([FromBody] ITable table) => Results.Ok();

        JsonNode schemas = await Transformed(handler);

        Assert.NotNull(schemas["ITable"]!["properties"]!["seats"]);
        Assert.True(
            JsonNode.DeepEquals(await Generated(handler), schemas),
            schemas.ToString()
        );
    }

    [Fact]
    public async Task TableMetFirstTakesTheSharedComponent()
    {
        JsonNode schemas = await Transformed(
            ([FromBody] TableFirstCommand command) => Results.Ok()
        );

        Assert.True(JsonNode.DeepEquals(await ExpectedTable(), schemas["ITable"]));
        Assert.Equal(
            "#/components/schemas/ITable",
            Reference(schemas, "TableFirstCommand", "relational")
        );
        Assert.Equal(
            "#/components/schemas/ITable",
            Reference(schemas, "TableFirstCommand", "own")
        );
    }

    [Fact]
    public async Task OwnTypeMetFirstKeepsTheSharedComponent()
    {
        JsonNode schemas = await Transformed(
            ([FromBody] OwnFirstCommand command) => Results.Ok()
        );

        Assert.NotNull(schemas["ITable"]!["properties"]!["seats"]);
        Assert.Null(schemas["ITable"]!["properties"]!["columns"]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OwnTypeWithItsOwnReferenceIdHasItsOwnComponent(bool tableFirst)
    {
        JsonNode schemas = Schemas(
            await new OpenApiApplication(
                tableFirst
                    ? ([FromBody] TableFirstCommand command) => Results.Ok()
                    : ([FromBody] OwnFirstCommand command) => Results.Ok(),
                _ => { },
                options =>
                {
                    _ = options.AddRelationalSchema();
                    options.CreateSchemaReferenceId = type =>
                        type.Type == typeof(ITable)
                            ? "DomainTable"
                            : OpenApiOptions.CreateDefaultSchemaReferenceId(type);
                }
            ).DocumentAsync()
        );
        string command = tableFirst ? "TableFirstCommand" : "OwnFirstCommand";

        Assert.True(JsonNode.DeepEquals(await ExpectedTable(), schemas["ITable"]));
        Assert.NotNull(schemas["DomainTable"]!["properties"]!["seats"]);
        Assert.Equal(
            "#/components/schemas/ITable",
            Reference(schemas, command, "relational")
        );
        Assert.Equal(
            "#/components/schemas/DomainTable",
            Reference(schemas, command, "own")
        );
    }
}
