# Data Model: CI Workflow Results

The workflow persists no application data. The following entities describe the run state and outputs exposed by GitHub Actions.

## Workflow Run

| Field | Type | Constraints |
|---|---|---|
| Event | `pull_request` or `push` | Only pull requests and pushes to `main` are in scope. |
| Changed paths | Set of repository-relative paths | Used for PR classification; not used to suppress checks on `main`. |
| Frontend selected | Boolean | True for frontend changes, shared CI workflow changes, or a push to `main`. |
| Backend selected | Boolean | True for backend/shared build changes, shared CI workflow changes, or a push to `main`. |

## Application Check

| Field | Type | Constraints |
|---|---|---|
| Application | `frontend` or `backend` | Each has a separate job and result. |
| Selection state | `selected` or `skipped` | Skipped only for an unrelated-only pull request. |
| Build result | `passed` or `failed` | A build failure fails the selected application check. |
| Unit-test result | `passed` or `failed` | A test failure fails the selected application check. |
| Coverage result | `passed`, `failed`, or `missing` | Must be independently produced for the application; missing is failure. |
| Overall result | `passed`, `failed`, or `skipped` | A selected check passes only if build, tests, report generation, and threshold validation pass. |

## Coverage Report

| Field | Type | Constraints |
|---|---|---|
| Application | `frontend` or `backend` | Reports cannot be combined across applications. |
| Metric | Line coverage percentage | The feature's enforced minimum is 80%. |
| Report format | Cobertura for backend; machine-readable Vitest output for frontend | Stored as a distinct CI artifact. |
| Included code | Application production/source files | Frontend includes source files regardless of whether tests imported them. Backend includes the established production assemblies. |
| Validation | Pass/fail | Missing, empty/unparseable, or below-threshold report fails its application check. |

## Relationships and State Transitions

- One workflow run creates one `frontend` check and one `backend` check; either check may be skipped for an unrelated PR.
- Each selected check creates one independent coverage report. Its report is not merged with the other application's report.
- `ci-gate` depends on both check jobs. It passes when every selected check passes and unselected checks are skipped; it fails when a selected check fails or is cancelled.
- A selected check transitions from `pending` to `running`, then to `passed` or `failed`. An unselected PR check transitions to `skipped`. A missing coverage report is a failure, never a successful terminal state.
