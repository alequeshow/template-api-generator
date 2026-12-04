# Research: Backend .NET 10 Migration

## Repository findings

- `ApiGenerator.sln` includes eight production backend projects under `src/` and three xUnit test projects under `tests/`.
- All eleven project files currently target `net9.0`.
- Microsoft ASP.NET Core and Microsoft.Extensions package references are on 9.x. The API test project uses `Microsoft.AspNetCore.TestHost` 9.x.
- The API Dockerfile uses `mcr.microsoft.com/dotnet/aspnet:9.0` and `mcr.microsoft.com/dotnet/sdk:9.0`.
- `.vscode/launch.json` points to the API's `bin/Debug/net9.0` output.
- Active .NET 9 guidance appears in `README.md`, `.agents/project-structure.md`, and `.agents/skills/generate-project/SKILL.md`. The latter contains generated launch-path and solution-target examples.
- Prior feature artifacts under `specs/001-add-repository-readme/` and `specs/002-backend-unit-tests/` describe the platform at the time and are historical unless directly used as current instructions.
- No `global.json` is present. `docker-compose.yml` builds the API using the repository Dockerfile.

## Decisions

### Framework and SDK

- **Decision**: Move all production and test project target frameworks together from `net9.0` to `net10.0`; use the .NET 10 SDK and ASP.NET Core 10 runtime.
- **Rationale**: The framework migration must cover every project in the solution, including tests. Microsoft's .NET 9-to-10 migration guidance identifies the `net10.0` target and .NET 10 SDK as the target platform.
- **Alternatives considered**: Migrating only the API was rejected because it leaves referenced libraries and tests on a mixed target, contrary to the feature requirement.
- **Sources**: [ASP.NET Core migration from 9.0 to 10.0](https://learn.microsoft.com/en-us/aspnet/core/migration/90-to-100?view=aspnetcore-10.0); [What's new in .NET 10](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-10/overview).

### Framework package versions and third-party dependencies

- **Decision**: Align Microsoft ASP.NET Core and Microsoft.Extensions package references with compatible stable 10.0 releases; check non-Microsoft dependencies individually and change them only when .NET 10 compatibility requires it.
- **Rationale**: The migration guidance calls for Microsoft framework package references to be on version 10 or later. It does not establish compatibility of MongoDB.Driver, Swashbuckle, xUnit, Moq, Coverlet, or the test SDK, so those need package-specific verification rather than a blanket version bump.
- **Alternatives considered**: Retaining all Microsoft 9.x package references was rejected because it leaves framework dependencies on the prior major line. Unverified upgrades of all third-party packages were rejected as unrelated scope.
- **Sources**: [ASP.NET Core migration from 9.0 to 10.0](https://learn.microsoft.com/en-us/aspnet/core/migration/90-to-100?view=aspnetcore-10.0); project package references in `src/` and `tests/`.

### Runtime and developer configuration

- **Decision**: Update the backend Docker SDK/runtime image tags and API launch output path to .NET 10. Do not introduce a `global.json` solely for this migration.
- **Rationale**: The Dockerfile and VS Code launch configuration directly encode the old runtime target. No SDK pin currently exists; adding one would impose a new repository-wide SDK selection policy not required by the feature.
- **Alternatives considered**: Updating project files alone was rejected because container builds and local launch would still select .NET 9. Adding a new SDK pin was deferred because there is no existing pinning convention or requirement.
- **Sources**: `src/Template.Api/Dockerfile`, `.vscode/launch.json`; [global.json overview](https://learn.microsoft.com/en-us/dotnet/core/tools/global-json).

### Breaking changes and test execution

- **Decision**: Review the .NET 10 and ASP.NET Core 10 breaking-change catalogs against used APIs, and keep the existing VSTest-based `dotnet test` workflow.
- **Rationale**: A successful compile alone does not establish runtime compatibility. The solution uses xUnit with `Microsoft.NET.Test.Sdk`; the .NET test guidance describes VSTest as the default, with Microsoft.Testing.Platform as a separate opt-in mode. No test-platform migration is needed for this framework upgrade.
- **Alternatives considered**: Moving to Microsoft.Testing.Platform during the same change was rejected as unrelated tooling churn.
- **Sources**: [Breaking changes in .NET 10](https://learn.microsoft.com/en-us/dotnet/core/compatibility/10.0); [ASP.NET Core 10 breaking changes](https://learn.microsoft.com/en-us/aspnet/core/breaking-changes/10/overview); [Run unit tests with `dotnet test`](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-with-dotnet-test).

### Scope of active versus historical guidance

- **Decision**: Update active setup, architecture, project-generation, and backend configuration instructions, but preserve historical feature specifications, research, task records, and examples unless they function as current operational guidance.
- **Rationale**: This preserves an accurate project history while removing misleading current setup instructions, in line with FR-004 and FR-005.
- **Alternatives considered**: Replacing every textual `.NET 9` occurrence repository-wide was rejected because it rewrites historical records and can alter unrelated frontend dependency versions.

## Research limitations

The exact stable 10.0.x package patch versions and third-party package compatibility must be confirmed during implementation from NuGet metadata and restore/build results. The breaking-change catalogs are broad; implementation should inspect only changes relevant to APIs actually used in this repository.
