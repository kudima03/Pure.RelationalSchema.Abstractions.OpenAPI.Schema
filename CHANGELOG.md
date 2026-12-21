# Changelog

All notable changes to Pure.RelationalSchema.Abstractions.OpenAPI.Schema are documented here.

Format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

---

## [0.1.0-preview.1.0.0] — 2026-12-21

### Added
- `AddRelationalSchema`, an extension method of `OpenApiOptions` that adds the relational schemas in one call.
- The items of a collection and the values of a dictionary of `IColumn`, `IIndex`, `ITable`, `IForeignKey` or `ISchema` now reference their components. Previously, with the converters registered, ASP.NET Core wrote them without items.

### Changed
- **Breaking:** `RelationalSchemaDocumentTransformer` is removed. Replace the registration:
  ```diff
  - options.AddDocumentTransformer<RelationalSchemaDocumentTransformer>();
  + options.AddRelationalSchema();
  ```
- The package now depends on `Pure.RelationalSchema.Abstractions` 1.3.0, to recognise its types.

### Fixed
- Property names now follow the `PropertyNamingPolicy` of the application's JSON options, as the converters of `Pure.RelationalSchema.Abstractions.Serialization.System` write them. Previously, they were always PascalCase, while a default ASP.NET Core application writes camelCase (`name`, `isUnique`, `foreignKeys`). An application without a naming policy still gets PascalCase.
- An application's own type named `IColumn`, `IIndex`, `ITable`, `IForeignKey` or `ISchema` keeps the schema ASP.NET Core generates for it. Previously, any component with one of these names was replaced. If a document has both a relational schema type and your own type with the same name, ASP.NET Core still writes one component for both; see "Types with the same names" in the README.
- The components that a relational schema references are now added to the document. Previously, with the converters registered, `ISchema` referenced `ITable`, `IForeignKey`, `IIndex` and `IColumn` components that the document did not have.

## [0.1.0-preview.0.4.0] — 2026-11-11

### Added
- Added .NET 11 (`net11.0`) support.

### Changed
- CI now installs only the .NET 11 SDK and excludes source-generated files from code coverage.

## [0.1.0-preview.0.3.1] — 2026-10-31

### Changed
- Updated `Microsoft.AspNetCore.OpenApi` to `10.0.14`.

## [0.1.0-preview.0.3.0] — 2026-10-22

### Changed
- Updated `Microsoft.OpenApi` to `2.13.0` and `Microsoft.AspNetCore.OpenApi` to `10.0.13`.
- The NuGet package now includes `README.md`.
- Assembly and file versions are now derived from the release tag.

## [0.1.0-preview.0.2.2] — 2026-09-10

- Maintenance release: dependency and build updates.

## [0.1.0-preview.0.2.1] — 2026-08-22

- Maintenance release: dependency and build updates.

## [0.1.0-preview.0.2.0] — 2026-08-14

- Maintenance release: dependency and build updates.

## [0.1.0-preview.0.1.3] — 2026-08-13

- Maintenance release: dependency and build updates.

## [0.1.0-preview.0.1.2] — 2026-08-06

### Fixed
- Pinned the `Microsoft.OpenApi` transitive dependency to `2.11.0`, resolving a known vulnerability (GHSA-v5pm-xwqc-g5wc) that was otherwise pulled in via `Microsoft.AspNetCore.OpenApi`'s minimum version resolution.

## [0.1.0-preview.0.1.1] — 2026-06-14

- Maintenance release: dependency and build updates.

## [0.1.0-preview.0.1.0] — 2026-05-14

### Added
- `RelationalSchemaDocumentTransformer` — an `IOpenApiDocumentTransformer` implementation that replaces the auto-generated OpenAPI schema components for `IColumn`, `IIndex`, `ITable`, `IForeignKey`, and `ISchema` with hand-authored schemas matching their actual JSON serialization output.
