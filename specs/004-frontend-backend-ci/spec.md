# Feature Specification: Frontend and Backend CI Workflows

**Feature Branch**: `main`

**Created**: 2026-12-08

**Status**: Draft

**Input**: User description: "I want to create an CI workflow for both front-end and backend apps. For an open pull request, only the CI workflow related to the changes should be triggered according to frontend or backend context. For on main branch, both frontend and backend workflows should be triggered. The actions should build and run unit tests and evaluate and report code coverage. No CD (deployment) should be handled in the current scope."

**Revision**: Application checks report coverage without enforcing the minimum; the aggregate gate independently enforces it and presents a results table.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Validate changed application on a pull request (Priority: P1)

A contributor opening or updating a pull request gets CI feedback for the frontend, backend, or both, based on the application areas affected by the changes.

**Why this priority**: Pull-request checks provide timely feedback while avoiding unrelated application checks.

**Independent Test**: Open test pull requests that change only frontend files, only backend files, and both application areas; verify that only the matching application checks run.

**Acceptance Scenarios**:

1. **Given** a pull request that changes only frontend application files, **When** CI runs, **Then** the frontend checks run and backend checks do not run.
2. **Given** a pull request that changes only backend application files, **When** CI runs, **Then** the backend checks run and frontend checks do not run.
3. **Given** a pull request that changes both applications or shared build configuration that affects both, **When** CI runs, **Then** both application checks run.
4. **Given** a pull request that changes only files unrelated to either application or their shared build configuration, **When** CI runs, **Then** neither application check runs.

---

### User Story 2 - Validate both applications on the main branch (Priority: P1)

A maintainer gets consistent validation of both applications whenever changes reach the main branch, regardless of which application files changed.

**Why this priority**: The main branch must remain buildable and tested across the complete repository.

**Independent Test**: Push a frontend-only change and a backend-only change to the main branch in separate test runs; verify both application checks run for each.

**Acceptance Scenarios**:

1. **Given** a change pushed to the main branch that affects only the frontend, **When** CI runs, **Then** both frontend and backend checks run.
2. **Given** a change pushed to the main branch that affects only the backend, **When** CI runs, **Then** both frontend and backend checks run.

---

### User Story 3 - Review build, test, and coverage results (Priority: P1)

A contributor or maintainer can see whether each application built and passed its unit tests, review its coverage result, and identify when it falls below the required minimum.

**Why this priority**: A workflow is useful only when it gives actionable verification feedback and consistently enforces the agreed quality floor.

**Independent Test**: Exercise passing and failing builds and tests, coverage below, at and above 80%, and unavailable coverage; verify application results, independent gate decisions, and the complete results table.

**Acceptance Scenarios**:

1. **Given** all selected applications build and pass their tests and each has at least 80% line coverage, **When** CI completes, **Then** the application checks and aggregate gate pass and report the measured coverage.
2. **Given** an application whose build or unit tests fail, **When** its CI check completes, **Then** that application's CI check fails and reports the failed validation.
3. **Given** an application builds and passes its tests but its coverage is below 80%, **When** CI completes, **Then** its application check does not fail because of coverage, while the aggregate gate fails and reports the measured coverage.
4. **Given** one application's coverage is below 80% and the other application's coverage is at least 80%, **When** both checks run, **Then** the gate evaluates them independently, fails overall, and displays both outcomes without combining percentages.
5. **Given** a selected application's coverage is missing or invalid, **When** the gate evaluates the run, **Then** it reports coverage as unavailable or invalid and fails without failing the application check solely for that reason.
6. **Given** an application was not selected, **When** the gate reports results, **Then** it includes that application as skipped with coverage not applicable; a selected check that fails, is cancelled, or unexpectedly skips blocks the gate.
7. **Given** change classification fails, **When** the gate evaluates the run, **Then** it fails and still reports the application results available to it.

## Edge Cases

- A pull request changes both application areas, so both relevant checks must run.
- A pull request changes shared build configuration that can affect both applications, so both checks must run.
- A pull request changes unrelated documentation or assets only, so neither application check is required.
- A selected application's coverage result cannot be produced or interpreted; the gate fails, and coverage alone does not fail the application check.
- A selected application check is cancelled or unexpectedly skipped, or change classification fails; the gate fails rather than treating it as an intentional skip.
- A change reaches the main branch that affects only one application; both checks still run.
- A pull request or main-branch run fails build or unit tests; the failure must be visible and must not be presented as a passing application check.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The CI process MUST provide distinct frontend and backend application checks.
- **FR-002**: For pull requests, CI MUST run only the application checks related to changed application areas. Changes affecting both applications or shared build configuration MUST run both checks; changes unrelated to either application or their shared build configuration MUST run neither.
- **FR-003**: When a change is pushed to the main branch, CI MUST run both frontend and backend checks regardless of the changed application area.
- **FR-004**: The frontend check MUST build the frontend, run its unit tests, and measure and report its line coverage without failing solely because coverage is below the minimum or unavailable.
- **FR-005**: The backend check MUST build the backend, run its unit tests, and measure and report its line coverage without failing solely because coverage is below the minimum or unavailable.
- **FR-006**: The aggregate gate MUST evaluate each selected application's line coverage independently against 80%; one application's coverage MUST NOT compensate for the other.
- **FR-007**: Build or unit-test failures MUST fail the affected application check. The aggregate gate MUST fail for failed, cancelled, or unexpectedly skipped selected checks; failed change classification; or selected coverage that is below 80%, missing, unreadable, malformed, or invalid. Only intentionally unselected checks may be skipped.
- **FR-008**: Coverage and build/test outcomes MUST be visible in the corresponding CI run. The gate MUST display a table in its summary and log with a row for each application, its selection/job status, coverage and threshold outcome, including on failure.
- **FR-009**: The feature MUST NOT deploy, publish, or otherwise release either application.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: In pull-request scenarios affecting only frontend files, only the frontend check runs; in scenarios affecting only backend files, only the backend check runs.
- **SC-002**: 100% of changes pushed to the main branch run both frontend and backend checks.
- **SC-003**: Both applications build and their unit tests run in every corresponding CI check.
- **SC-004**: In all tested combinations, the gate passes only when every selected check succeeds and each selected application's valid line coverage is at least 80%; coverage alone does not fail an application check.
- **SC-005**: Contributors can determine each application's build and unit-test result from its CI run and see both application rows, coverage and gate outcomes in the gate summary and log, including failures and intentional skips.
- **SC-006**: No CI run created by this feature deploys or releases an application.

## Assumptions

- "Frontend" means the repository's frontend application; "backend" means its backend application and associated backend test projects.
- Pull-request change context is determined by the affected application and shared build configuration. A change to shared configuration that affects both applications runs both checks; unrelated documentation-only or asset-only changes run neither.
- Coverage means line coverage, with an independent minimum of 80% for each application as clarified by the user.
- The existing unit-test suites are the baseline to run. Additional or updated unit tests may be needed to satisfy the coverage minimum.
- The main-branch requirement applies to changes pushed to `main`, including changes merged from pull requests.
- Reporting coverage in CI run results is in scope; deployment, release, and external publication are not.
