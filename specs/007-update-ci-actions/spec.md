# Feature Specification: Remove CI Node.js Deprecation Warnings

**Feature Branch**: `007-update-ci-actions`

**Created**: 2026-12-18

**Status**: Draft

**Input**: Remove Node.js 20 deprecation warnings for the reported backend and frontend actions, and the subsequently reported `dorny/paths-filter@v3` action in the pull-request changes job.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Run CI without deprecated-runtime warnings (Priority: P1)

A contributor or maintainer can run the backend and frontend CI workflows and receive results without Node.js 20 deprecation warnings for the actions identified in the request.

**Why this priority**: Removing these warnings keeps CI feedback clear and prevents the workflows from relying on actions that are being forced onto a newer runtime.

**Independent Test**: Run each workflow in a CI event that invokes its affected jobs and inspect its run log for the identified warnings while confirming the existing checks complete.

**Acceptance Scenarios**:

1. **Given** a backend workflow run, **When** its jobs execute, **Then** the run contains no Node.js 20 deprecation warning for checkout, setup-dotnet, or artifact upload.
2. **Given** a frontend workflow run, **When** its jobs execute, **Then** the run contains no Node.js 20 deprecation warning for checkout, setup-node, or artifact upload.
3. **Given** either workflow runs after the warning is removed, **When** its existing build, test, and artifact steps execute, **Then** those steps retain their current behavior and report their results.
4. **Given** a pull request targeting `main`, **When** the changes job classifies changed paths, **Then** it emits no Node.js 20 deprecation warning for `dorny/paths-filter` and retains the existing frontend and backend selection behavior.

### Edge Cases

- An action is used more than once in a workflow; every affected invocation must be free of the cited warning.
- An action update changes its accepted inputs or behavior; existing workflow steps must continue to complete and produce their expected results.
- A warning appears for an action other than those named in this specification; it remains outside this feature's scope.
- A push to `main` skips `paths-filter`; warning removal for that action must be verified on a pull-request run where the step executes.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The backend CI workflow MUST no longer emit the cited Node.js 20 deprecation warnings for `actions/checkout`, `actions/setup-dotnet`, or `actions/upload-artifact`.
- **FR-002**: The frontend CI workflow MUST no longer emit the cited Node.js 20 deprecation warnings for `actions/checkout`, `actions/setup-node`, or `actions/upload-artifact`.
- **FR-003**: The workflows MUST preserve their existing build, test, and artifact-handling outcomes while addressing the cited warnings.
- **FR-004**: The change MUST remain limited to the actions and workflows implicated by the reported warnings; unrelated CI behavior MUST remain unchanged.
- **FR-005**: The pull-request changes job MUST no longer emit the cited Node.js 20 deprecation warning for `dorny/paths-filter`.
- **FR-006**: Pull-request path classification and frontend/backend job selection MUST retain their existing behavior.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Backend CI run logs contain zero Node.js 20 deprecation warnings for each of the three named action types.
- **SC-002**: Frontend CI run logs contain zero Node.js 20 deprecation warnings for each of the three named action types.
- **SC-003**: Both workflows complete their existing build, test, and artifact steps successfully after the warning-related changes.
- **SC-004**: Review of the workflow runs confirms the warning-free outcome without loss of existing CI results or artifacts.
- **SC-005**: A pull-request run that executes `paths-filter` contains zero Node.js 20 deprecation warnings for that action, with path classification and selected checks behaving as before.

## Assumptions

- The actions named in this specification are the complete scope for this change; other actions and unrelated CI warnings are out of scope.
- The workflows should use action releases compatible with the runtime required by GitHub Actions, rather than suppressing or hiding the warnings.
- Existing workflow triggers, build and test coverage, and artifact behavior are intended to remain unchanged.
