# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

All `dotnet` commands must be run from the `./src` directory.

```bash
dotnet restore
dotnet build --no-restore -warnaserror
dotnet format --verify-no-changes          # check formatting (CI enforces this)
dotnet tool install -g csharpier && csharpier check .   # check csharpier style (CI enforces this)
dotnet format && csharpier format .        # auto-fix code style
dotnet test --no-build --verbosity normal  # run unit tests
dotnet pack --configuration Release -p:Version=<version> --output .
```

CI additionally passes `-p:AssemblyVersion` (pinned to the major) and `-p:FileVersion`; see `.github/workflows/publish-nuget.yml`.

## Architecture

This is a NuGet library targeting `net10.0` and `net11.0` with **one public entry point**: `AddRelationalSchema`, an extension method of `OpenApiOptions` (`RelationalSchemaOpenApiOptionsExtensions`) that registers the internal `RelationalSchemaSchemaTransformer`, an `IOpenApiSchemaTransformer` (from `Microsoft.AspNetCore.OpenApi`).

ASP.NET Core describes the `Pure.RelationalSchema.Abstractions` interfaces (`IColumn`, `IIndex`, `ITable`, `IForeignKey`, `ISchema`) by reflection, or as `{}` when the converters of `Pure.RelationalSchema.Abstractions.Serialization.System` are registered, and writes a collection of them without `items`. The schema transformer:

- recognises the five types by `context.JsonTypeInfo.Type == typeof(...)`, so an application's own types with the same short names are never touched (the package references `Pure.RelationalSchema.Abstractions` for this);
- replaces their schemas in place with objects matching the JSON the converters write. The converters serialize the `Pure.RelationalSchema` records, so the property names are the abstractions' property names converted by `context.JsonTypeInfo.Options.PropertyNamingPolicy` (`policy?.ConvertName(name) ?? name`): camelCase in a default ASP.NET Core app, PascalCase without a policy. `IColumn.Type` is a string, since `IColumnType` is written as its name;
- refers to the other four types through `context.GetOrCreateSchemaAsync(typeof(...))`, which runs the transformer for them and which ASP.NET Core turns into a `$ref` to a component named by `CreateSchemaReferenceId`. Do not set an `OpenApiSchemaReference` there: ASP.NET Core's reference resolution inlines the target of a reference set by a schema transformer;
- sets `items` (collections) or `additionalProperties` (`JsonTypeInfoKind.Dictionary`) of a schema whose `JsonTypeInfo.ElementType` is one of the five types the same way.

ASP.NET Core keeps one component per name, that of the type it meets first, so a relational type and an application's type with the same short name share one component unless the application renames its own with `CreateSchemaReferenceId`; the README shows how.

Another package (such as `Pure.RelationalSchema.Storage.Abstractions.OpenAPI.Schema`) refers to these schemas from its own schema transformer with `context.GetOrCreateSchemaAsync(typeof(ITable))` and calls `AddRelationalSchema` from its own registration method; registering it twice gives the same document.

If the JSON format of the serialization package or the abstractions change, update the schemas, the `Expected/Components.json` snapshot and the README together.

**AOT:** `IsAotCompatible = true`. The schemas are built in code, anew on each call, without reflection.

**Package validation:** `EnablePackageValidation = true` with `PackageValidationBaselineVersion = 0.1.0-preview.0.4.0`. Breaking API changes fail the build.

**Publishing:** triggered by pushing a semver tag (pattern `*.*.*`). The tag name becomes the `PackageVersion`. Packages are pushed to both GitHub Packages and NuGet.org.

**Tests:** xUnit project under `./src/Tests/`, targeting net11.0. All tests run an in-memory application set up as the README tells (`OpenApiApplication`, on `TestServer`: primitive and relational schema converters registered, `AddRelationalSchema`, one `POST /request` endpoint per test), unless a test configures the JSON or OpenAPI options otherwise:

- `RelationalSchemaOpenApiOptionsExtensionsTests`: the generated document against `Expected/Components.json`, naming policies, collections and dictionaries, component names from `CreateSchemaReferenceId`, and a schema transformer of another package that refers to `ITable`
- `SameNameTypesTests`: an application's own `ITable` (`Domain/`), alone and together with the relational one
- `SerializationConformanceTests`: the JSON the application writes for a schema of the published `Pure.RelationalSchema` records, checked against its own document for each naming policy

The test project is on `Microsoft.NET.Sdk`, so it sets `InterceptorsNamespaces` for the `AddOpenApi` source generator; without it the build fails with CS9137. CI requires ≥ 19 % line coverage (warning at 99 %) and ≥ 98 % mutation score (dotnet-stryker, Complete level).

## Code Style

Enforced by `.editorconfig` + `dotnet format` + CSharpier. Non-obvious rules:

- No `var` — always use explicit types (`csharp_style_var_*= false`)
- No expression-bodied methods or constructors; expression-bodied properties/accessors/lambdas are required
- File-scoped namespaces (`csharp_style_namespace_declarations = file_scoped`)
- `using` directives outside the namespace
- Private fields prefixed with `_` and camelCase; no non-private instance fields
- Max line length: 90 characters
- All analyzers promoted to `warning`; build runs `-warnaserror`

## Commit Messages

Do not mention Claude or AI assistance in commit messages.
