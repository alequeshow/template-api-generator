# Implementation Plan: Backend .NET 10 Migration

**Branch**: `main` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

## Summary

Migrate all eight production backend projects and three backend test projects to .NET 10, align Microsoft framework packages and backend runtime/build configuration, and update active backend guidance. Preserve historical .NET 9 feature records, all frontend files and behavior, existing API contracts, and the instruction not to execute the `generate-project` or `schema-mapper` skills. Validate the complete solution build and all three existing test suites.

## Technical Context

**Language/Version**: C# on .NET 10 (`net10.0`); nullable reference types are enabled in production projects.

**Primary Dependencies**: ASP.NET Core, Microsoft.Extensions, MongoDB.Driver, Swashbuckle, xUnit, Moq, Microsoft.NET.Test.Sdk, VSTest, and Coverlet.

**Storage**: MongoDB 7.0 via Docker Compose; no storage or schema changes.

**Testing**: Three xUnit projects in `tests/`; run through `dotnet test ApiGenerator.sln`.

**Target Platform**: .NET 10 SDK and ASP.NET Core 10 runtime; local development and Docker-based backend execution.

**Project Type**: Layered .NET Web API solution with supporting libraries and tests; a separate React frontend is out of scope.

**Performance Goals**: No performance change intended; preserve existing behavior and baseline.

**Constraints**: Keep public API behavior and frontend files unchanged; migrate all backend project target frameworks together; verify compatibility of Microsoft and third-party packages; preserve historical records; do not invoke `generate-project` or `schema-mapper`.

**Scale/Scope**: Eight production projects in `src/`, three test projects in `tests/`, the API Dockerfile and VS Code launch configuration, and active backend documentation and skill guidance. The repository has no current `global.json`.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle / constraint | Assessment |
|---|---|
| Layered architecture and contracts | Pass. No layer redesign or public contract change is planned; an API compatibility contract records the preservation requirement. |
| Generator integrity | Pass. No generated solution is produced and neither generation skill is executed. Relevant active instructions may be updated as documentation. |
| Authentication and security boundaries | Pass. No authentication behavior, secrets, or security boundaries are intentionally changed. Framework changes require API regression checks. |
| Accessible, consistent UI | Pass; no frontend UI or frontend configuration is in scope. |
| Evidence-based verification | Pass. The complete solution build and all three test suites are specified, with failures reported rather than skipped. |
| Project constraints | Pass. Work is limited to backend migration and active guidance; frontend applications are unchanged. |

No constitution exception is required.

## Project Structure

### Documentation (this feature)

```text
specs/003-backend-dotnet10-migration/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
└── contracts/
    └── backend-api-compatibility.md
```

### Source Code (repository root)

```text
ApiGenerator.sln
src/
├── Template.Api/                 # API and Dockerfile
├── Template.Application/
├── Template.Contract/
├── Template.DatabaseFactory/
├── Template.Infrastructure/
├── Template.Model/
├── Template.Repository/
├── Template.Security/
└── Template.Frontend/            # Explicitly excluded
tests/
├── Template.Api.Tests/
├── Template.Application.Tests/
└── Template.Security.Tests/
.agents/                          # Active backend architecture and skills guidance
.vscode/                          # API launch target and development tasks
README.md
docker-compose.yml
```

**Structure Decision**: Retain the existing layered solution and its project boundaries. Change only backend project/runtime/configuration targets and active backend instructions; keep frontend application files and historical feature artifacts untouched.

## Complexity Tracking

No constitution violations or additional architectural components are introduced.

## Phase 0: Research

Research findings and migration decisions are in [research.md](research.md). The repository inspection resolved the initial technical unknowns: it has eight production projects and three test projects in `ApiGenerator.sln`, backend Docker and VS Code runtime targets, and no existing SDK pin. No product or API behavior clarification remains.

## Phase 1: Design and Contracts

- [Data model](data-model.md) records the backend projects and guidance/reference classifications that define migration scope.
- [Backend API compatibility contract](contracts/backend-api-compatibility.md) captures the unchanged external API invariants.
- [Quickstart](quickstart.md) defines repeatable restore, build, test, and active-guidance checks.

### Post-design Constitution Check

Pass. The design preserves layering, the existing external API, authentication boundaries, frontend scope, and evidence-based verification. No exception is required.
