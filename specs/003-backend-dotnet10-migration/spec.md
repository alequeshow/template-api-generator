# Feature Specification: Backend .NET 10 Migration

**Feature Branch**: `main`

**Created**: 2026-12-04

**Status**: Draft

**Input**: User description: "migrate backend projects to dotnet 10; update current guidance/configuration is migrated while historically accurate records are excluded of dotnet 9 to 10 in documentations, skills and related files; make sure application build properly and tests run; no change to frontend apps; no execution of generate-project and schema-mapper skills"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Build and verify backend projects (Priority: P1)

A backend maintainer can build the repository's backend projects and run their automated tests on the supported .NET 10 target, so the template remains usable after the platform upgrade.

**Why this priority**: A migration that cannot build or pass its existing backend tests is not usable.

**Independent Test**: Build the backend solution and run the existing backend automated test suites; confirm the commands complete successfully and the tests pass.

**Acceptance Scenarios**:

1. **Given** the repository's backend projects and tests, **When** a maintainer builds the backend solution using the .NET 10 target, **Then** every backend project builds successfully.
2. **Given** the backend test suites, **When** a maintainer runs them after the migration, **Then** all existing backend tests execute and pass.

---

### User Story 2 - Follow current backend guidance (Priority: P2)

A contributor can use the repository's active backend documentation, skills, and related setup guidance and find .NET 10 as the current target, without being misled by outdated .NET 9 instructions.

**Why this priority**: Accurate guidance prevents contributors from creating or maintaining backend projects against an obsolete target.

**Independent Test**: Review active backend guidance and related configuration, and verify that current target instructions consistently specify .NET 10; confirm historical records remain unchanged where they accurately describe prior work.

**Acceptance Scenarios**:

1. **Given** active documentation, skills, and related backend configuration, **When** a contributor follows the setup and project-target guidance, **Then** it consistently directs them to .NET 10.
2. **Given** historical changelog, release-note, or prior feature records that accurately describe .NET 9 at the time, **When** the migration is complete, **Then** those historical references remain accurate and are not rewritten as current guidance.

---

### User Story 3 - Preserve frontend applications (Priority: P3)

A frontend maintainer continues to use the frontend applications without changes introduced by the backend migration.

**Why this priority**: The requested platform upgrade is explicitly limited to backend projects.

**Independent Test**: Compare frontend application files before and after the migration and confirm none were changed.

**Acceptance Scenarios**:

1. **Given** the frontend applications and their configuration, **When** the backend migration is completed, **Then** no frontend application files or behavior are changed by this work.

### Edge Cases

- A backend project or test project is not covered by the primary build/test command; it must still be included in the verification scope or the exclusion must be explicitly justified.
- A build or test failure is caused by an unavailable dependency, environment, or unrelated baseline issue; the failure must be reported accurately rather than treated as a successful verification.
- An active document contains a historical .NET 9 example; update it only when it functions as current backend guidance, and preserve it when it documents a past event.
- Frontend and backend setup files coexist; update only the backend-specific portions and keep frontend application files unchanged.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: All backend application and test projects in the repository MUST target .NET 10 after the migration.
- **FR-002**: The backend solution MUST build successfully with its .NET 10 target.
- **FR-003**: All existing backend automated test suites MUST be runnable after the migration and MUST pass.
- **FR-004**: Active backend documentation, skills, and related setup/configuration MUST identify .NET 10 as the current target and MUST NOT provide .NET 9 as current backend guidance.
- **FR-005**: Historically accurate changelog, release-note, and prior feature references to .NET 9 MUST remain unchanged unless they serve as active backend guidance.
- **FR-006**: Frontend application source, configuration, and behavior MUST remain unchanged by this migration.
- **FR-007**: The `generate-project` and `schema-mapper` skills MUST NOT be executed as part of this feature.

### Key Entities

- **Backend project**: A backend application, supporting library, or backend test project included in the repository's solution and migration scope.
- **Active backend guidance**: Documentation, skill instructions, or related configuration that currently directs contributors on backend setup, targeting, building, or testing.
- **Historical reference**: A prior specification, changelog, release note, or other record that describes .NET 9 as a fact about past work rather than current guidance.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of in-scope backend application and test projects build successfully on the upgraded supported platform.
- **SC-002**: 100% of existing backend automated test suites run and pass after the migration.
- **SC-003**: 100% of reviewed active backend setup and targeting guidance identifies the upgraded platform as current; no active backend guidance presents the superseded platform as current.
- **SC-004**: Zero frontend application files are changed by this migration.
- **SC-005**: Contributors can identify the supported backend platform and the applicable build/test verification steps from the active repository guidance without encountering conflicting current instructions.

## Assumptions

- "Backend projects" includes the repository's backend application, supporting libraries, and backend test projects, but excludes frontend applications and their project configuration.
- "Documentation, skills and related files" includes active repository-authored backend guidance and backend build/setup configuration. Historical records that accurately refer to past .NET 9 usage are preserved.
- The `generate-project` and `schema-mapper` instructions may be updated as active guidance when relevant, but neither skill is invoked or executed during this feature.
- Existing backend functionality, public contracts, and frontend behavior are not intended to change as part of a framework-target migration.
- Verification uses the repository's existing backend build and test commands; any environment or baseline limitation is reported rather than silently skipped.
