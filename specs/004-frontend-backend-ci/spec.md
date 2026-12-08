# Feature Specification: Frontend and Backend CI Workflows

**Feature Branch**: `main`

**Created**: 2026-12-08

**Status**: Draft

**Input**: User description: "I want to create an CI workflow for both front-end and backend apps. For an open pull request, only the CI workflow related to the changes should be triggered according to frontend or backend context. For on main branch, both frontend and backend workflows should be triggered. The actions should build and run unit tests and evaluate and report code coverage. No CD (deployment) should be handled in the current scope."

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

**Independent Test**: Run each application's checks with passing and failing build, test, and coverage outcomes; verify the result and reported coverage are available and that each application is evaluated independently.

**Acceptance Scenarios**:

1. **Given** an application with a successful build and passing unit tests, **When** its coverage is at least 80%, **Then** its CI check passes and reports the measured coverage.
2. **Given** an application whose build or unit tests fail, **When** its CI check completes, **Then** that application's CI check fails and reports the failed validation.
3. **Given** an application whose measured coverage is below 80%, **When** its CI check completes, **Then** that application's CI check fails and reports the measured coverage.
4. **Given** one application's coverage is below 80% and the other application's coverage is at least 80%, **When** both application checks run, **Then** each check reports and evaluates its own result without combining coverage percentages.

## Edge Cases

- A pull request changes both application areas, so both relevant checks must run.
- A pull request changes shared build configuration that can affect both applications, so both checks must run.
- A pull request changes unrelated documentation or assets only, so neither application check is required.
- A coverage result cannot be produced or interpreted; the affected application check must fail rather than report success without evaluating its minimum.
- A change reaches the main branch that affects only one application; both checks still run.
- A pull request or main-branch run fails build or unit tests; the failure must be visible and must not be presented as a passing application check.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The CI process MUST provide distinct frontend and backend application checks.
- **FR-002**: For pull requests, CI MUST run only the application checks related to changed application areas. Changes affecting both applications or shared build configuration MUST run both checks; changes unrelated to either application or their shared build configuration MUST run neither.
- **FR-003**: When a change is pushed to the main branch, CI MUST run both frontend and backend checks regardless of the changed application area.
- **FR-004**: The frontend check MUST build the frontend application, run its unit tests, measure and report its code coverage, and pass only when its line coverage is at least 80%.
- **FR-005**: The backend check MUST build the backend application, run its unit tests, measure and report its code coverage, and pass only when its line coverage is at least 80%.
- **FR-006**: Each application's coverage MUST be measured and evaluated independently; coverage from one application MUST NOT compensate for coverage below 80% in the other.
- **FR-007**: A build failure, unit-test failure, inability to produce a coverage result, or coverage below the application's minimum MUST result in a failing check for that application.
- **FR-008**: Coverage results and build/test outcomes MUST be visible to contributors and maintainers in the corresponding CI run.
- **FR-009**: The feature MUST NOT deploy, publish, or otherwise release either application.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: In pull-request scenarios affecting only frontend files, only the frontend check runs; in scenarios affecting only backend files, only the backend check runs.
- **SC-002**: 100% of changes pushed to the main branch run both frontend and backend checks.
- **SC-003**: Both applications build and their unit tests run in every corresponding CI check.
- **SC-004**: Each application's reported line coverage is at least 80% for its check to pass; a result below 80% fails that application's check.
- **SC-005**: Contributors can determine each application's build result, unit-test result, and measured coverage from its CI run.
- **SC-006**: No CI run created by this feature deploys or releases an application.

## Assumptions

- "Frontend" means the repository's frontend application; "backend" means its backend application and associated backend test projects.
- Pull-request change context is determined by the affected application and shared build configuration. A change to shared configuration that affects both applications runs both checks; unrelated documentation-only or asset-only changes run neither.
- Coverage means line coverage, with an independent minimum of 80% for each application as clarified by the user.
- The existing unit-test suites are the baseline to run. Additional or updated unit tests may be needed to satisfy the coverage minimum.
- The main-branch requirement applies to changes pushed to `main`, including changes merged from pull requests.
- Reporting coverage in CI run results is in scope; deployment, release, and external publication are not.
