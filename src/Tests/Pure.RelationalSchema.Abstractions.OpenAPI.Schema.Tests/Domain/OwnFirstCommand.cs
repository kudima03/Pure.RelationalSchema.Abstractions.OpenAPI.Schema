using RelationalTable = Pure.RelationalSchema.Abstractions.Table.ITable;

namespace Pure.RelationalSchema.Abstractions.OpenAPI.Schema.Tests.Domain;

/// <summary>
/// A request body that holds the application's own type, then a relational schema table
/// with the same short name.
/// </summary>
public sealed record OwnFirstCommand(ITable Own, RelationalTable Relational);
