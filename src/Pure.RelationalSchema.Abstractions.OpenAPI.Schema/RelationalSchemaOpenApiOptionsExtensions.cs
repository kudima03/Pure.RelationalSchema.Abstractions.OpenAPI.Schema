using Microsoft.AspNetCore.OpenApi;

namespace Pure.RelationalSchema.Abstractions.OpenAPI.Schema;

/// <summary>
/// Adds the schemas of the relational schema abstractions of
/// <c>Pure.RelationalSchema.Abstractions</c> to the OpenAPI documents of an application.
/// </summary>
public static class RelationalSchemaOpenApiOptionsExtensions
{
    /// <summary>
    /// Replaces the schemas ASP.NET Core generates for <c>IColumn</c>, <c>IIndex</c>,
    /// <c>ITable</c>, <c>IForeignKey</c> and <c>ISchema</c> with schemas matching their
    /// JSON as written by <c>Pure.RelationalSchema.Abstractions.Serialization.System</c>,
    /// and makes the items of a collection and the values of a dictionary of them
    /// reference their components. The property names follow the
    /// <c>PropertyNamingPolicy</c> of the JSON options the document is generated with.
    /// </summary>
    /// <remarks>
    /// Only the schemas of those types are replaced: the application's own types with the
    /// same short names keep their schemas.
    /// </remarks>
    /// <param name="options">The options of the OpenAPI document.</param>
    /// <returns>The same options, for further configuration.</returns>
    public static OpenApiOptions AddRelationalSchema(this OpenApiOptions options)
    {
        return options.AddSchemaTransformer(new RelationalSchemaSchemaTransformer());
    }
}
