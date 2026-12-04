# Research: Backend Unit Tests

**Feature**: `002-backend-unit-tests`
**Date**: 2026-12-01

## Decisions

### Three independent xUnit projects targeting .NET 9

- **Decision**: Create `Template.Api.Tests`, `Template.Application.Tests`, and `Template.Security.Tests` as separate `net9.0` test projects under root `tests/`. Use xUnit with the VSTest runner and Moq 4.x. Align test SDK/package versions with the installed .NET 9 SDK and each package's compatibility requirements during implementation; keep ASP.NET Core test-host packages on the 9.x line.
- **Rationale**: This directly satisfies the one-project-per-production-project requirement and keeps each suite independently runnable. Moq controls interfaces such as repositories, validators, authentication services, and token/password services; instantiate concrete handlers rather than mocking non-virtual concrete members.
- **Alternatives considered**: A single combined test project violates the requirement for a respective test project per production project. NUnit/MSTest and substitute mocking libraries conflict with the specified xUnit/Moq stack. xUnit's VSTest-compatible setup is preferred over a Microsoft.Testing.Platform-only setup because the selected Coverlet collector integrates with VSTest.

### In-process API endpoint tests

- **Decision**: Test mapped API endpoints using `Microsoft.AspNetCore.TestHost` and a test-built `WebApplication`, mapping the existing public endpoint-mapper extensions. Register real application handlers with mocked interface dependencies; configure test authentication where routes require authorization. Assert response status, payload/error mapping, and relevant collaborator calls.
- **Rationale**: The repository exposes route mapping methods but uses inline endpoint lambdas and concrete handler parameters. A test host exercises actual routing/serialization/error behavior without invoking production `Program.cs`, requiring MongoDB, or changing production code. Test `ApiHandler` directly for its exception-to-HTTP mappings.
- **Alternatives considered**: Calling anonymous endpoint lambdas directly is not practical. `WebApplicationFactory<Program>` couples tests to application startup and may require production visibility or infrastructure replacement. Refactoring endpoints into named handlers would violate the no-production-change constraint. TestServer is in-process; a live server or database is unnecessary.
- **Limitation to validate**: `WithOpenApi` and authorization metadata may require the corresponding test services. Register endpoint API explorer and a minimal test authentication scheme/policy as necessary; do not broaden the test into live infrastructure or modify production code.

### Aggregate Cobertura line coverage

- **Decision**: Add `coverlet.collector` to each test project and use VSTest runsettings to include only the solution's API, Application, and Security assemblies. For the template, use `[Template.Api]*,[Template.Application]*,[Template.Security]*`; adapt the filters to `{SolutionName}` for generated solutions. Collect and merge the template Cobertura results with ReportGenerator and verify at least 80% combined production line coverage. No generated-solution coverage threshold or generation run is required for feature validation.
- **Rationale**: Collector output is compatible with the standard `dotnet test` workflow and supports per-project execution. ReportGenerator can merge separate test-project results, allowing the threshold to be evaluated against the combined production denominator, rather than mistakenly requiring 80% in every project or counting test assemblies.
- **Alternatives considered**: `coverlet.msbuild` has native threshold options but requires care to enforce an aggregate threshold across multiple test projects. Visual Studio-only coverage is not a portable CLI/CI check. A small CI validation step may be needed to fail if the merged Cobertura/report summary is below 80%; do not exclude ordinary production source to inflate the percentage.
- **Coverage scope**: Exclude test assemblies and compiler-generated/build-output artifacts. Include all production files in the three specified projects, including schema-generated handlers and endpoint mappers compiled into the generated Application and API assemblies. Exclude frontend code and other backend projects; report any genuine coverage limitation rather than excluding source to meet the threshold.

### Project generation and schema mapping

- **Decision**: Update `.agents/skills/generate-project/SKILL.md` to copy, rename, and reference the three backend test projects under generated root `tests/`, and include them in the generated solution regardless of frontend selection. Update `.agents/skills/schema-mapper/SKILL.md` to generate tests for every entity's query/command handlers, API routes, and other behavior-bearing backend classes in the corresponding existing test projects. Validate the instructions through manual review, not generated solution execution.
- **Rationale**: Project generation is directed by the `.agents` skill documents. Their test-generation instructions must stay aligned with the template and cover every schema entity, while manual review avoids the cost of generating variants solely for feature validation.
- **Test placement**: `{SolutionName}.Application.Tests` gets per-entity handler tests using Moq repository interfaces; `{SolutionName}.Api.Tests` gets route tests using the real mapper/handlers in an in-process test host. The generated `{SolutionName}.Security.Tests` uses the corresponding renamed template suite. No project is created per entity and no frontend test assets are generated.
- **Code-pattern compatibility**: The schema-mapper examples must use current repository contracts (`HandleAsync`, `Command<T>.Value`, `Result<T>`, and model-to-contract mapping), so generated handler and API tests compile against the actual layers. Tests are added without changing established generated endpoint behavior or security configuration.
- **Alternatives considered**: Leaving the generator and schema-mapper unchanged would create test coverage only in the template repository and leave generated solutions/entity handlers without tests. A single test project would violate the one-project-per-backend-layer requirement.

## Evidence and References

- Microsoft, **Unit testing code coverage**: https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-code-coverage
- Microsoft, **Integration tests in ASP.NET Core** (in-process test server overview): https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-9.0
- Coverlet, **VSTest integration** (collector, runsettings, filters, and platform compatibility): https://raw.githubusercontent.com/coverlet-coverage/coverlet/master/Documentation/VSTestIntegration.md
- NuGet package version metadata, to be rechecked when implementation pins compatible versions: `https://api.nuget.org/v3-flatcontainer/{xunit,moq,microsoft.net.test.sdk,xunit.runner.visualstudio,coverlet.collector,microsoft.aspnetcore.testhost}/index.json`

The research pass could not retrieve a dedicated Microsoft Minimal API unit-testing page or the Coverlet MSBuild integration page. The endpoint-test design is therefore based on the repository's existing public mapper methods and the ASP.NET Core in-process integration-test model; validate required test-host registrations when implementing.
