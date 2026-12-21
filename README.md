# Pure.RelationalSchema.Abstractions.OpenAPI.Schema

OpenAPI schemas for **Pure.RelationalSchema.Abstractions**: correct schema components for `IColumn`, `IIndex`, `ITable`, `IForeignKey`, and `ISchema` in ASP.NET Core OpenAPI output.

[![.NET build & test](https://github.com/kudima03/Pure.RelationalSchema.Abstractions.OpenAPI.Schema/actions/workflows/build-and-test.yml/badge.svg?branch=main)](https://github.com/kudima03/Pure.RelationalSchema.Abstractions.OpenAPI.Schema/actions/workflows/build-and-test.yml)
[![Build and Deploy](https://github.com/kudima03/Pure.RelationalSchema.Abstractions.OpenAPI.Schema/actions/workflows/publish-nuget.yml/badge.svg?branch=main)](https://github.com/kudima03/Pure.RelationalSchema.Abstractions.OpenAPI.Schema/actions/workflows/publish-nuget.yml)
[![NuGet](https://img.shields.io/nuget/v/Pure.RelationalSchema.Abstractions.OpenAPI.Schema)](https://www.nuget.org/packages/Pure.RelationalSchema.Abstractions.OpenAPI.Schema)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

## Overview

ASP.NET Core's built-in OpenAPI generator introspects types at startup and emits schema components based on .NET reflection. When your endpoints use `Pure.RelationalSchema.Abstractions` interface types, the generated schemas do not match the JSON written at runtime by [`Pure.RelationalSchema.Abstractions.Serialization.System`](https://github.com/kudima03/Pure.RelationalSchema.Abstractions.Serialization.System): with its converters registered, `ISchema` becomes an empty schema (`{}`), and a collection of columns an array without items.

`Pure.RelationalSchema.Abstractions.OpenAPI.Schema` provides one extension method, `AddRelationalSchema`, which:

- replaces the generated schemas of the five relational schema interface types with schemas matching the JSON the converters write, with the property names your JSON options give them;
- makes the items of a collection and the values of a dictionary of those types reference their components.

The schemas are built in code, without reflection, so the package works under trimming and native AOT.

## API

| Name | Kind | Description |
|------|------|-------------|
| `RelationalSchemaOpenApiOptionsExtensions.AddRelationalSchema` | extension method of `OpenApiOptions` | Replaces the generated schemas of `IColumn`, `IIndex`, `ITable`, `IForeignKey` and `ISchema`, and points the items of a collection and the values of a dictionary of those types at their components. Returns the same options. |

### Schemas

With the default JSON options of ASP.NET Core (camelCase):

| Component | Properties |
|-----------|------------|
| `IColumn` | `name` (string), `type` (string, the column type's name) |
| `IIndex` | `isUnique` (boolean), `columns` (array of `IColumn`) |
| `ITable` | `name` (string), `columns` (array of `IColumn`), `indexes` (array of `IIndex`) |
| `IForeignKey` | `referencingTable` (`ITable`), `referencingColumns` (array of `IColumn`), `referencedTable` (`ITable`), `referencedColumns` (array of `IColumn`) |
| `ISchema` | `name` (string), `tables` (array of `ITable`), `foreignKeys` (array of `IForeignKey`) |

A component references the components it needs, and they are added to the document: `ISchema` brings all five.

### Property names

The converters write the `Pure.RelationalSchema` records with your JSON options, so their property names follow `JsonSerializerOptions.PropertyNamingPolicy`. The schemas follow the same policy, read from the JSON options the OpenAPI document is generated with (`ConfigureHttpJsonOptions`):

| `PropertyNamingPolicy` | `IIndex` properties |
|------------------------|---------------------|
| default of ASP.NET Core (`JsonNamingPolicy.CamelCase`) | `isUnique`, `columns` |
| `null` | `IsUnique`, `Columns` |
| `JsonNamingPolicy.SnakeCaseLower` | `is_unique`, `columns` |
| your own `JsonNamingPolicy` | whatever its `ConvertName` returns |

### Types with the same names

The relational schema types are recognised by their .NET types, so your own type named `IColumn`, `IIndex`, `ITable`, `IForeignKey` or `ISchema` keeps the schema ASP.NET Core generates for it.

ASP.NET Core names a component after the short name of its type and keeps one component per name. So if one document has both a relational schema type and your own type with the same name, they share one component, and it describes the type ASP.NET Core meets first. To separate them, give your type its own component name:

```csharp
using Microsoft.AspNetCore.OpenApi;

builder.Services.AddOpenApi(options =>
{
    options.AddRelationalSchema();
    options.CreateSchemaReferenceId = type =>
        type.Type == typeof(MyApp.ITable)
            ? "MyAppTable"
            : OpenApiOptions.CreateDefaultSchemaReferenceId(type);
});
```

### Schemas of other packages

A package that describes its own types with an `IOpenApiSchemaTransformer` can refer to these schemas with `context.GetOrCreateSchemaAsync(typeof(ITable))`. With `AddRelationalSchema` registered, ASP.NET Core writes that as a reference to the `ITable` component and adds it with the components it needs. `AddRelationalSchema` can be called more than once with the same result, so such a package can call it from its own registration method.

## Target Frameworks

- .NET 10
- .NET 11

## Installation

```
dotnet add package Pure.RelationalSchema.Abstractions.OpenAPI.Schema
```

## Usage

Add the relational schemas, and register the `System.Text.Json` converters they describe: those of [`Pure.RelationalSchema.Abstractions.Serialization.System`](https://github.com/kudima03/Pure.RelationalSchema.Abstractions.Serialization.System), and those of [`Pure.Primitives.Abstractions.Serialization.System`](https://github.com/kudima03/Pure.Primitives.Abstractions.Serialization.System), which write names as strings and `isUnique` as a boolean:

```csharp
using System.Text.Json.Serialization;
using Pure.Primitives.Abstractions.Serialization.System;
using Pure.RelationalSchema.Abstractions.OpenAPI.Schema;
using Pure.RelationalSchema.Abstractions.Serialization.System;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi(options => options.AddRelationalSchema());

builder.Services.ConfigureHttpJsonOptions(options =>
{
    foreach (JsonConverter converter in new PrimitiveConverters())
    {
        options.SerializerOptions.Converters.Add(converter);
    }

    foreach (JsonConverter converter in new RelationalSchemaConverters())
    {
        options.SerializerOptions.Converters.Add(converter);
    }
});
```

The schemas describe the JSON as minimal API endpoints write it with these options. MVC controllers use their own JSON options (`AddJsonOptions`); give them the same naming policy.

### Migrating from 0.1.0-preview.0.x

```diff
 builder.Services.AddOpenApi(options =>
 {
-    options.AddDocumentTransformer<RelationalSchemaDocumentTransformer>();
+    options.AddRelationalSchema();
 });
```

## Dependencies

- [`Pure.RelationalSchema.Abstractions`](https://github.com/kudima03/Pure.RelationalSchema.Abstractions) — the types whose schemas are replaced
- [`Microsoft.AspNetCore.OpenApi`](https://www.nuget.org/packages/Microsoft.AspNetCore.OpenApi) — `IOpenApiSchemaTransformer`
- [`Microsoft.OpenApi`](https://www.nuget.org/packages/Microsoft.OpenApi) — the OpenAPI document model
