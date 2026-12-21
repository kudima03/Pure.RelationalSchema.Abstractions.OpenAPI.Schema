using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.Abstractions.ForeignKey;
using Pure.RelationalSchema.Abstractions.Index;
using Pure.RelationalSchema.Abstractions.Schema;
using Pure.RelationalSchema.Abstractions.Table;

namespace Pure.RelationalSchema.Abstractions.OpenAPI.Schema;

/// <summary>
/// Replaces the schemas ASP.NET Core generates for <see cref="IColumn"/>,
/// <see cref="IIndex"/>, <see cref="ITable"/>, <see cref="IForeignKey"/> and
/// <see cref="ISchema"/> with schemas matching their JSON as written by
/// <c>Pure.RelationalSchema.Abstractions.Serialization.System</c>, and makes the items of
/// a collection and the values of a dictionary of them reference their components.
/// </summary>
/// <remarks>
/// The types are matched by <see cref="JsonTypeInfo.Type"/>, so an application's own
/// types with the same short names keep their schemas. The property names are those of
/// the abstractions, converted by the <see cref="JsonSerializerOptions.PropertyNamingPolicy"/>
/// of the options the OpenAPI document is generated with, as the converters write them.
/// A schema of one of the types references the others through
/// <see cref="OpenApiSchemaTransformerContext.GetOrCreateSchemaAsync"/>, which ASP.NET Core
/// writes as a reference to their components and names with
/// <see cref="OpenApiOptions.CreateSchemaReferenceId"/>. The schemas are built in code,
/// without reflection, so the transformer is trimming- and native AOT-compatible.
/// </remarks>
internal sealed class RelationalSchemaSchemaTransformer : IOpenApiSchemaTransformer
{
    private static readonly Type[] RelationalTypes =
    [
        typeof(IColumn),
        typeof(IIndex),
        typeof(ITable),
        typeof(IForeignKey),
        typeof(ISchema),
    ];

    /// <summary>
    /// Replaces the schema of a relational schema abstraction. Sets <c>items</c> of a
    /// collection, or <c>additionalProperties</c> of a dictionary, whose element type is
    /// one of them to the schema of that type, which ASP.NET Core writes as a reference to
    /// its component. Other schemas are left as they are.
    /// </summary>
    /// <param name="schema">The schema to transform.</param>
    /// <param name="context">The transformer context: the schema's type, the JSON options,
    /// and the schemas of other types.</param>
    /// <param name="cancellationToken">Cancels generating the schemas of other types.
    /// </param>
    /// <returns>A task that completes when the schema is transformed.</returns>
    public async Task TransformAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        JsonTypeInfo type = context.JsonTypeInfo;
        JsonNamingPolicy? policy = type.Options.PropertyNamingPolicy;

        if (type.ElementType is { } elementType && RelationalTypes.Contains(elementType))
        {
            OpenApiSchema element = await Reference(
                elementType,
                context,
                cancellationToken
            );

            if (type.Kind == JsonTypeInfoKind.Dictionary)
            {
                schema.AdditionalProperties = element;
            }
            else
            {
                schema.Items = element;
            }
        }

        if (type.Type == typeof(IColumn))
        {
            Replace(
                schema,
                new Dictionary<string, IOpenApiSchema>
                {
                    [Name(policy, nameof(IColumn.Name))] = String(),
                    // IColumnType is written as its name
                    [Name(policy, nameof(IColumn.Type))] = String(),
                }
            );
        }
        else if (type.Type == typeof(IIndex))
        {
            Replace(
                schema,
                new Dictionary<string, IOpenApiSchema>
                {
                    [Name(policy, nameof(IIndex.IsUnique))] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Boolean,
                    },
                    [Name(policy, nameof(IIndex.Columns))] = await Array<IColumn>(
                        context,
                        cancellationToken
                    ),
                }
            );
        }
        else if (type.Type == typeof(ITable))
        {
            Replace(
                schema,
                new Dictionary<string, IOpenApiSchema>
                {
                    [Name(policy, nameof(ITable.Name))] = String(),
                    [Name(policy, nameof(ITable.Columns))] = await Array<IColumn>(
                        context,
                        cancellationToken
                    ),
                    [Name(policy, nameof(ITable.Indexes))] = await Array<IIndex>(
                        context,
                        cancellationToken
                    ),
                }
            );
        }
        else if (type.Type == typeof(IForeignKey))
        {
            Replace(
                schema,
                new Dictionary<string, IOpenApiSchema>
                {
                    [Name(policy, nameof(IForeignKey.ReferencingTable))] =
                        await Reference(typeof(ITable), context, cancellationToken),
                    [Name(policy, nameof(IForeignKey.ReferencingColumns))] =
                        await Array<IColumn>(context, cancellationToken),
                    [Name(policy, nameof(IForeignKey.ReferencedTable))] = await Reference(
                        typeof(ITable),
                        context,
                        cancellationToken
                    ),
                    [Name(policy, nameof(IForeignKey.ReferencedColumns))] =
                        await Array<IColumn>(context, cancellationToken),
                }
            );
        }
        else if (type.Type == typeof(ISchema))
        {
            Replace(
                schema,
                new Dictionary<string, IOpenApiSchema>
                {
                    [Name(policy, nameof(ISchema.Name))] = String(),
                    [Name(policy, nameof(ISchema.Tables))] = await Array<ITable>(
                        context,
                        cancellationToken
                    ),
                    [Name(policy, nameof(ISchema.ForeignKeys))] =
                        await Array<IForeignKey>(context, cancellationToken),
                }
            );
        }
    }

    private static string Name(JsonNamingPolicy? policy, string name)
    {
        return policy?.ConvertName(name) ?? name;
    }

    private static void Replace(
        OpenApiSchema schema,
        Dictionary<string, IOpenApiSchema> properties
    )
    {
        schema.Type = JsonSchemaType.Object;
        schema.Properties = properties;
    }

    private static OpenApiSchema String()
    {
        return new OpenApiSchema { Type = JsonSchemaType.String };
    }

    private static async Task<OpenApiSchema> Array<T>(
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        return new OpenApiSchema
        {
            Type = JsonSchemaType.Array,
            Items = await Reference(typeof(T), context, cancellationToken),
        };
    }

    private static Task<OpenApiSchema> Reference(
        Type type,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        return context.GetOrCreateSchemaAsync(type, null, cancellationToken);
    }
}
