namespace Pure.RelationalSchema.Abstractions.OpenAPI.Schema.Tests.Domain;

/// <summary>An application's own type with the short name of a relational schema type.</summary>
public interface ITable
{
    public int Seats { get; }

    public string Waiter { get; }
}
