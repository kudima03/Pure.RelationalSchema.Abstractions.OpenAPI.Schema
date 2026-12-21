using Pure.Primitives.Bool;
using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.Abstractions.Schema;
using Pure.RelationalSchema.Abstractions.Table;
using Pure.RelationalSchema.ColumnType;
using RelationalColumn = Pure.RelationalSchema.Column.Column;
using RelationalForeignKey = Pure.RelationalSchema.ForeignKey.ForeignKey;
using RelationalIndex = Pure.RelationalSchema.Index.Index;
using RelationalTable = Pure.RelationalSchema.Table.Table;
using SchemaRecord = Pure.RelationalSchema.Schema.Schema;
using String = Pure.Primitives.String.String;

namespace Pure.RelationalSchema.Abstractions.OpenAPI.Schema.Tests;

/// <summary>
/// A schema of the published <c>Pure.RelationalSchema</c> implementations with every kind
/// of element: two tables with columns and indexes, and a foreign key between them.
/// </summary>
internal static class SampleSchema
{
    public static ISchema Value()
    {
        IColumn customerId = new RelationalColumn(new String("id"), new UuidColumnType());
        IColumn orderId = new RelationalColumn(new String("id"), new UuidColumnType());
        IColumn orderCustomer = new RelationalColumn(
            new String("customer_id"),
            new UuidColumnType()
        );
        ITable customers = new RelationalTable(
            new String("customers"),
            [
                customerId,
                new RelationalColumn(new String("name"), new StringColumnType()),
            ],
            [new RelationalIndex(new True(), [customerId])]
        );
        ITable orders = new RelationalTable(
            new String("orders"),
            [orderId, orderCustomer],
            [
                new RelationalIndex(new True(), [orderId]),
                new RelationalIndex(new False(), [orderCustomer]),
            ]
        );

        return new SchemaRecord(
            new String("shop"),
            [customers, orders],
            [new RelationalForeignKey(orders, [orderCustomer], customers, [customerId])]
        );
    }
}
