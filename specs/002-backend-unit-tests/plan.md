# Implementation Plan: Backend Unit Tests

**Branch**: `002-backend-unit-tests` (planned; current checkout is `main`) | **Date**: 2026-12-01 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/002-backend-unit-tests/spec.md`

## Summary

Add three independent .NET 9 xUnit test projects under root `tests/`, corresponding to `Template.Api`, `Template.Application`, and `Template.Security`, and require the project-generation skill to create the corresponding test projects in generated solutions. Update the schema-mapper skill to emit behavior tests for every generated entity's handlers, API routes, and other behavior-bearing classes. Use Moq for controllable interface dependencies, exercise API routes in an in-process test host, and aggregate line coverage for the three in-scope template assemblies. Preserve production behavior and keep frontend tests out of scope; the template's combined line-coverage target is at least 80%. Validate the generation guidance by manual review, without generating solutions for feature validation.

## Technical Context

**Language/Version**: C# on .NET 9 (`net9.0`; nullable reference types enabled in the production projects)

**Primary Dependencies**: xUnit using the VSTest runner, Moq 4.x, `Microsoft.NET.Test.Sdk`, `Microsoft.AspNetCore.TestHost` 9.x, `coverlet.collector`, and ReportGenerator for merging/reporting coverage

**Storage**: None in tests; repository interfaces and other replaceable collaborators are controlled with Moq, with no live MongoDB or network dependency

**Testing**: Three project-specific xUnit suites; `dotnet test`; Coverlet Cobertura collection filtered to the three in-scope assemblies; ReportGenerator aggregation

**Target Platform**: .NET 9 / ASP.NET Core

**Project Type**: Layered .NET solution with an ASP.NET Core Minimal API

**Performance Goals**: Not applicable; unit-test feedback should not require external service startup

**Constraints**: No changes to existing production code solely for tests; three corresponding test projects under root `tests/` in the template and generated solutions; combined template production line coverage at least 80%; no frontend tests; exclude test/compiler-generated/build-output code from coverage, and include schema-generated production source within an in-scope assembly if generated coverage is collected. No generated-solution coverage threshold or feature-validation generation run is required.

**Scale/Scope**: Three test projects for `Template.Api`, `Template.Application`, and `Template.Security`, plus solution-name-adapted counterparts and schema-specific entity handler/API-route tests in generated solutions

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

### Before Phase 0

- **Layered Architecture and Contracts**: PASS — tests will reside outside `src/`, reference the existing projects, and assert existing contracts without changing public API behavior.
- **Generator Integrity**: PASS — generator and schema-mapper guidance will be updated to add tests under generated root `tests/` while preserving generated production behavior and schema output boundaries.
- **Authentication and Security Boundaries**: PASS — security tests exercise password/token behavior with ephemeral test configuration; no production secrets or token values are committed or logged.
- **Accessible, Consistent UI**: N/A — frontend and UI tests are explicitly out of scope.
- **Evidence-Based Verification**: PASS — plan defines independent template test runs, template solution build and aggregate coverage verification, and manual review of generation instructions.
- **Constraints/gates**: PASS — three named projects only, no production changes, and no live infrastructure in unit-test scenarios. Coverage must be measured honestly; no production source will be excluded to make the threshold pass.

### After Phase 1 Design

- **Layered Architecture and Contracts**: PASS — tests verify the existing HTTP and application/security behavior; production contracts remain unchanged.
- **Generator Integrity**: PASS — the generator adds only test assets and solution entries under `tests/`; schema-mapper tests cover generated handlers/routes without changing their production behavior.
- **Authentication and Security Boundaries**: PASS — auth route tests use test authentication/configuration, while security service tests use non-production signing settings and never expose secrets.
- **Accessible, Consistent UI**: N/A — no UI change.
- **Evidence-Based Verification**: PASS — quickstart provides template commands, the 80% combined-line threshold check, and a manual skill-review procedure. Manual review does not prove generated solutions build or generated tests pass; the template report includes all executable production lines in the three assemblies.
- **Unjustified violations**: None.

## Project Structure

### Documentation (this feature)

```text
specs/002-backend-unit-tests/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── backend-api-test-contract.md
└── tasks.md              # Created in Phase 2; not part of this plan workflow
```

### Source Code (repository root)
```text
tests/
├── Template.Api.Tests/
│   └── Template.Api.Tests.csproj
├── Template.Application.Tests/
│   └── Template.Application.Tests.csproj
├── Template.Security.Tests/
    └── Template.Security.Tests.csproj
└── coverage.runsettings

src/
├── Template.Api/
├── Template.Application/
└── Template.Security/

_output/{SolutionName}/
├── tests/
│   ├── {SolutionName}.Api.Tests/
│   ├── {SolutionName}.Application.Tests/
│   ├── {SolutionName}.Security.Tests/
│   └── coverage.runsettings
└── src/
    ├── {SolutionName}.Api/
    ├── {SolutionName}.Application/
    └── {SolutionName}.Security/
```

**Structure Decision**: Keep each test project in a named child directory of root `tests/`, alongside rather than inside `src/`. In generated solutions, adapt the project/namespace names and references to `{SolutionName}` and include all three projects in the generated solution file, regardless of frontend selection. For every entity, schema-specific handler tests belong in the generated Application test project, route tests in the API test project, and other behavior-bearing backend classes receive tests in the corresponding project. The Security test project is copied and adapted from the template. Do not add frontend tests, trivial data-container tests, or a separate project per entity.

## Complexity Tracking

> **Fill ONLY if Constitution Check has violations that must be justified**

None.
