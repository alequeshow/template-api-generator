# Feature Specification: Remove CI Node.js Deprecation Warnings

**Feature Branch**: `007-update-ci-actions`

**Created**: 2026-12-18

**Status**: Draft

**Input**: User description: "I want to review the ci pipeline configuration to remove the warnings related below: backend Node.js 20 is deprecated. The following actions target Node.js 20 but are being forced to run on Node.js 24: actions/checkout@v4, actions/setup-dotnet@v4, actions/upload-artifact@v4. frontend Node.js 20 is deprecated. The following actions target Node.js 20 but are being forced to run on Node.js 24: actions/checkout@v4, actions/setup-node@v4, actions/upload-artifact@v4."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Run CI without deprecated-runtime warnings (Priority: P1)

A contributor or maintainer can run the backend and frontend CI workflows and receive results without Node.js 20 deprecation warnings for the actions identified in the request.

**Why this priority**: Removing these warnings keeps CI feedback clear and prevents the workflows from relying on actions that are being forced onto a newer runtime.

**Independent Test**: Run each workflow in a CI event that invokes its affected jobs and inspect its run log for the identified warnings while confirming the existing checks complete.

**Acceptance Scenarios**:

1. **Given** a backend workflow run, **When** its jobs execute, **Then** the run contains no Node.js 20 deprecation warning for checkout, setup-dotnet, or artifact upload.
2. **Given** a frontend workflow run, **When** its jobs execute, **Then** the run contains no Node.js 20 deprecation warning for checkout, setup-node, or artifact upload.
3. **Given** either workflow runs after the warning is removed, **When** its existing build, test, and artifact steps execute, **Then** those steps retain their current behavior and report their results.

### Edge Cases

- An action is used more than once in a workflow; every affected invocation must be free of the cited warning.
- An action update changes its accepted inputs or behavior; existing workflow steps must continue to complete and produce their expected results.
- A warning appears for an action not listed in the request; this feature's scope is limited to the named actions and workflows.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The backend CI workflow MUST no longer emit the cited Node.js 20 deprecation warnings for `actions/checkout`, `actions/setup-dotnet`, or `actions/upload-artifact`.
- **FR-002**: The frontend CI workflow MUST no longer emit the cited Node.js 20 deprecation warnings for `actions/checkout`, `actions/setup-node`, or `actions/upload-artifact`.
- **FR-003**: The workflows MUST preserve their existing build, test, and artifact-handling outcomes while addressing the cited warnings.
- **FR-004**: The change MUST remain limited to the actions and workflows implicated by the reported warnings; unrelated CI behavior MUST remain unchanged.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Backend CI run logs contain zero Node.js 20 deprecation warnings for each of the three named action types.
- **SC-002**: Frontend CI run logs contain zero Node.js 20 deprecation warnings for each of the three named action types.
- **SC-003**: Both workflows complete their existing build, test, and artifact steps successfully after the warning-related changes.
- **SC-004**: Review of the workflow runs confirms the warning-free outcome without loss of existing CI results or artifacts.

## Assumptions

- The reported warning list is the complete scope for this change; unlisted actions and unrelated CI warnings are out of scope.
- The workflows should use action releases compatible with the runtime required by GitHub Actions, rather than suppressing or hiding the warnings.
- Existing workflow triggers, build and test coverage, and artifact behavior are intended to remain unchanged.
