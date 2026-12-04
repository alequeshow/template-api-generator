---
description: "Task list for the backend .NET 10 migration"
---

# Tasks: Backend .NET 10 Migration

**Input**: Design documents from `specs/003-backend-dotnet10-migration/`

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/backend-api-compatibility.md`

**Tests**: No new test-authoring tasks are required. The existing solution build and test suites are explicitly required verification.

**Organization**: Tasks are grouped by user story so the migration, contributor guidance, and frontend-scope guarantee can be delivered and verified independently.

## Phase 1: Setup

**Purpose**: Confirm the local SDK and solution entry point needed for migration work.

- [X] T001 Confirm a stable .NET 10 SDK is available with `dotnet --list-sdks` and identify `ApiGenerator.sln` as the solution verification entry point.

---

## Phase 2: Foundational

**Purpose**: Move all backend application, library, and test projects onto the common target before story-specific verification.

- [X] T002 [P] Set the eight production projects to `net10.0` and align their Microsoft ASP.NET Core and Microsoft.Extensions package references with compatible stable 10.0 releases in `src/Template.Api/Template.Api.csproj`, `src/Template.Application/Template.Application.csproj`, `src/Template.Contract/Template.Contract.csproj`, `src/Template.DatabaseFactory/Template.DatabaseFactory.csproj`, `src/Template.Infrastructure/Template.Infrastructure.csproj`, `src/Template.Model/Template.Model.csproj`, `src/Template.Repository/Template.Repository.csproj`, and `src/Template.Security/Template.Security.csproj`; retain third-party package versions unless compatibility evidence requires a change.
- [X] T003 [P] Set the three backend test projects to `net10.0` and align Microsoft package references with compatible stable 10.0 releases in `tests/Template.Api.Tests/Template.Api.Tests.csproj`, `tests/Template.Application.Tests/Template.Application.Tests.csproj`, and `tests/Template.Security.Tests/Template.Security.Tests.csproj`; retain other test dependencies unless compatibility evidence requires a change.

**Checkpoint**: All eleven in-scope projects target .NET 10; story work can proceed.

---

## Phase 3: User Story 1 - Build and verify backend projects (Priority: P1) - MVP

**Goal**: Build the backend solution and run every existing backend test suite on .NET 10 without changing public API behavior.

**Independent Test**: Run `dotnet restore ApiGenerator.sln`, `dotnet build ApiGenerator.sln --no-restore`, and `dotnet test ApiGenerator.sln --no-build`; confirm all eleven projects build and all three existing test suites pass.

### Implementation and verification

- [X] T004 [P] [US1] Update the API container SDK/runtime tags to .NET 10 and update both API launch output paths to `net10.0` in `src/Template.Api/Dockerfile` and `.vscode/launch.json`.
- [X] T005 [US1] Restore, build, and run all existing backend tests using `dotnet restore ApiGenerator.sln`, `dotnet build ApiGenerator.sln --no-restore`, and `dotnet test ApiGenerator.sln --no-build`; record exact outcomes and investigate failures rather than treating them as passed.
- [X] T006 [US1] Verify the compatibility invariants in `specs/003-backend-dotnet10-migration/contracts/backend-api-compatibility.md` against the API integration tests in `tests/Template.Api.Tests/` and compare the generated OpenAPI surface with a baseline when available; document any comparison that cannot be performed.

**Checkpoint**: The complete backend solution builds and the existing test suites pass, with API compatibility checked independently of the frontend.

---

## Phase 4: User Story 2 - Follow current backend guidance (Priority: P2)

**Goal**: Ensure active backend setup, architecture, and project-generation guidance identifies .NET 10 and gives contributors the build/test commands, while historical records remain accurate.

**Independent Test**: Review the active guidance files and verify they consistently name .NET 10 as the current backend target and provide the applicable restore, build, and test commands; confirm historical .NET 9 records are unchanged.

### Implementation

- [X] T007 [P] [US2] Update the current backend target and SDK prerequisites in `README.md`, and document the applicable `dotnet restore ApiGenerator.sln`, `dotnet build ApiGenerator.sln --no-restore`, and `dotnet test ApiGenerator.sln --no-build` commands.
- [X] T008 [P] [US2] Update the current backend platform description in `.agents/project-structure.md`.
- [X] T009 [P] [US2] Update .NET target and generated launch-path examples to .NET 10 in `.agents/skills/generate-project/SKILL.md` without invoking the `generate-project` skill.

**Checkpoint**: Contributors receive consistent current .NET 10 guidance, and historical feature records remain intact.

---

## Phase 5: User Story 3 - Preserve frontend applications (Priority: P3)

**Goal**: Leave all frontend application source and configuration untouched by the backend migration.

**Independent Test**: Inspect the migration diff and confirm it contains no changed files under `src/Template.Frontend/`.

### Verification

- [X] T010 [US3] Confirm the final diff contains no frontend application or configuration changes under `src/Template.Frontend/`.

**Checkpoint**: The migration remains limited to backend projects, backend configuration, and active backend guidance.

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Confirm the final change set meets the active-guidance and historical-record boundaries.

- [X] T011 Review `README.md`, `.agents/project-structure.md`, `.agents/skills/generate-project/SKILL.md`, `specs/003-backend-dotnet10-migration/quickstart.md`, and historical records under `specs/001-add-repository-readme/` and `specs/002-backend-unit-tests/`; confirm active backend directions use .NET 10, README.md documents the applicable restore/build/test commands, and historically accurate .NET 9 references remain unchanged; confirm neither the `generate-project` nor `schema-mapper` skill was executed.

## Implementation Results

- Validation used an isolated stable .NET SDK 10.0.404; no repository-wide SDK pin was added.
- `dotnet restore ApiGenerator.sln` — passed.
- `dotnet build ApiGenerator.sln --no-restore` — passed.
- `dotnet test ApiGenerator.sln --no-build` — passed; 68 tests total (18 API, 44 application, 6 security).
- Restore/build reported existing NU1902/NU1903 advisories for transitive SharpCompress 0.30.1 and Snappier 1.0.0 dependencies; those third-party versions were not changed. The build also retains SYSLIB0060 warnings for the existing `Rfc2898DeriveBytes` constructors in `PasswordHasher.cs`.
- API integration tests passed. No OpenAPI snapshot/baseline exists in the repository, so a before/after generated OpenAPI comparison could not be performed.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; confirm the local SDK and solution entry point first.
- **Foundational (Phase 2)**: Depends on Setup; all eleven project target/package updates must complete before solution verification.
- **User Story 1 (Phase 3)**: Depends on Foundational; runtime configuration, build/tests, and API compatibility can then be completed.
- **User Story 2 (Phase 4)**: Depends on Foundational; documentation updates can proceed in parallel with User Story 1.
- **User Story 3 (Phase 5)**: Final diff check depends on all implementation work in User Stories 1 and 2.
- **Polish (Phase 6)**: Depends on all user stories.

### User Story Dependencies

- **User Story 1 (P1)**: Depends on the foundational project migration; independent of User Story 2.
- **User Story 2 (P2)**: Depends on the foundational project migration; independent of User Story 1.
- **User Story 3 (P3)**: Verification depends on the User Story 1 and 2 changes being complete so the complete diff can be checked.

### Parallel Opportunities

- T002 and T003 update separate production and test project files and can proceed in parallel.
- T004 can run alongside T007-T009 because these tasks edit distinct runtime and guidance files.
- T007, T008, and T009 touch separate guidance files and can proceed in parallel.
- Once T002 and T003 are complete, User Stories 1 and 2 can proceed in parallel.
- T005 and T006 are verification activities and may be run independently after the relevant project and compatibility changes are complete.

## Parallel Example: User Story 2

```text
Task: T007 Update current backend target and SDK prerequisites in README.md
Task: T008 Update current backend platform description in .agents/project-structure.md
Task: T009 Update .NET target and launch-path examples in .agents/skills/generate-project/SKILL.md
```

## Implementation Strategy

### MVP First (User Story 1)

1. Complete T001 to confirm the .NET 10 SDK and `ApiGenerator.sln`.
2. Complete T002 and T003 to migrate all backend project targets and compatible Microsoft packages.
3. Complete T004 to update backend runtime and launch configuration.
4. Complete T005 and T006 to validate build, tests, and API compatibility.
5. Stop and evaluate the independently testable backend migration.

### Incremental Delivery

1. Complete Setup and Foundational tasks so all backend projects share the .NET 10 target.
2. Deliver User Story 1 and verify the backend solution and API compatibility.
3. Deliver User Story 2 in parallel where capacity allows; verify active guidance and retained history.
4. Complete User Story 3's final frontend-diff check and the cross-cutting review.
