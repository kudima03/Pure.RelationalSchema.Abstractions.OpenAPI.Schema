using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using RelationalTable = Pure.RelationalSchema.Abstractions.Table.ITable;

namespace Pure.RelationalSchema.Abstractions.OpenAPI.Schema.Tests.Domain;

/// <summary>
/// The schema transformer of another package, which describes <see cref="IRows"/> as an
/// object with the table the rows are stored in.
/// </summary>
public sealed class RowsSchemaTransformer : IOpenApiSchemaTransformer
{
    public async Task TransformAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        if (context.JsonTypeInfo.Type == typeof(IRows))
        {
            schema.Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["table"] = await context.GetOrCreateSchemaAsync(
                    typeof(RelationalTable),
                    null,
                    cancellationToken
                ),
            };
        }
    }
}
