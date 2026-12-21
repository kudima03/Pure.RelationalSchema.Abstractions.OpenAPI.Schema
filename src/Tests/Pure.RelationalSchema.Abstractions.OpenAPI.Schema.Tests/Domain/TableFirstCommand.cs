using RelationalTable = Pure.RelationalSchema.Abstractions.Table.ITable;

namespace Pure.RelationalSchema.Abstractions.OpenAPI.Schema.Tests.Domain;

/// <summary>
/// A request body that holds a relational schema table, then the application's own type
/// with the same short name.
/// </summary>
public sealed record TableFirstCommand(RelationalTable Relational, ITable Own);
