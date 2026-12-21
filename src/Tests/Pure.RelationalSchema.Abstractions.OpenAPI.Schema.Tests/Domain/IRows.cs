namespace Pure.RelationalSchema.Abstractions.OpenAPI.Schema.Tests.Domain;

/// <summary>
/// A type of another package whose schema refers to a relational schema table, as the
/// stored rows of a table do.
/// </summary>
public interface IRows
{
    public int Count { get; }
}
