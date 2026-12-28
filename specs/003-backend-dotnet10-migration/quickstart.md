# Quickstart: Backend .NET 10 Migration

## Prerequisites

- .NET 10 SDK installed.
- Repository restored from source with `ApiGenerator.sln` at the root.
- NuGet feed access for package restore.

Confirm the SDK is installed:

```text
dotnet --list-sdks
```

Expected: at least one stable `10.0.x` SDK is listed. `global.json` selects the test runner but does not pin an SDK.

## Restore, build, and test

From the repository root:

```text
dotnet restore ApiGenerator.sln
dotnet build ApiGenerator.sln --no-restore
dotnet test --solution ApiGenerator.sln --no-build
```

Expected results:

- Restore succeeds for all eight backend production projects and three backend test projects.
- Build succeeds for every project in the solution.
- All tests in `Template.Api.Tests`, `Template.Application.Tests`, and `Template.Security.Tests` execute and pass.

If a command fails because of an environment limitation, unavailable dependency, or baseline failure, record the exact command and failure rather than treating it as passed.

## Verify migration scope

Review all eleven project files and confirm each targets `net10.0`. Check that Microsoft ASP.NET Core and Microsoft.Extensions references resolve to compatible 10.0 packages, and that remaining third-party dependencies restore successfully.

Review active backend guidance and configuration in `README.md`, `.agents/`, `.vscode/`, the API Dockerfile, and backend project files. Confirm no current setup or target instruction directs contributors to .NET 9. Treat prior feature records under `specs/001-add-repository-readme/` and `specs/002-backend-unit-tests/` as historical unless a specific file is actively used as setup guidance.

Confirm the diff contains no changes under `src/Template.Frontend/` and that no generation skill was executed.

## Optional container smoke check

When Docker is available and local environment values are configured according to `README.md`, run:

```text
docker compose up --build
```

Expected: MongoDB becomes healthy and the API container builds and starts on the configured local API port. Stop the services with `docker compose down` after the smoke check.
