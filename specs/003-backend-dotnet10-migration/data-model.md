# Data Model: Backend .NET 10 Migration

This feature changes project/runtime metadata and active guidance, not application-domain data. No database schema, persisted document, or user-facing DTO changes are planned.

## Backend Project

Represents an in-scope project in `ApiGenerator.sln`.

| Field | Description |
|---|---|
| `name` | Project identity, such as `Template.Api` or `Template.Api.Tests`. |
| `kind` | Production backend library/API or backend test project. |
| `targetFramework` | Required target after migration: `net10.0`. |
| `dependencies` | Project references and NuGet dependencies that must restore and build on the target framework. |

**Relationships**: Production projects may reference other production projects. Each test project references the production code it exercises. All eleven projects belong to the same solution-level migration and verification scope.

**Validation rules**:

- Every production and test project in the solution targets `net10.0`.
- Microsoft ASP.NET Core and Microsoft.Extensions packages use compatible 10.0 releases.
- Other package references remain only when restore/build confirms compatibility.
- All projects restore and build through `ApiGenerator.sln`; all three test suites run.

## Active Backend Guidance

Represents repository-authored instructions that currently describe backend setup, targeting, generation, building, or runtime launch.

| Field | Description |
|---|---|
| `source` | Repository-relative documentation, skill, or configuration path. |
| `purpose` | Contributor action or backend target described by the source. |
| `currentTarget` | Must identify .NET 10 when the source states a current target. |

**Validation rules**: Current backend instructions must not direct contributors to target or install .NET 9. The generation-skill text may be revised as documentation without executing that skill.

## Historical Reference

Represents a retained record of a previous feature or implementation that accurately used .NET 9.

| Field | Description |
|---|---|
| `source` | Historical specification, research, task, or other record. |
| `historicalTarget` | The platform that was current when the recorded work occurred. |
| `operational` | Whether the text is still an active instruction; historical records default to false unless used operationally. |

**Validation rules**: Preserve accurate historical .NET 9 statements. Reclassify and update a reference only if it currently directs implementation or setup.
