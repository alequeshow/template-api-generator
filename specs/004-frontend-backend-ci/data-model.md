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
| Selection state | `selected` or `unselected` | Either application may be unselected on a pull request. |
| Build result | `passed` or `failed` | A build failure fails the selected application check. |
| Unit-test result | `passed` or `failed` | A test failure fails the selected application check. |
| Coverage result | Valid percentage or `missing`/`invalid` | Independently reported; unavailable coverage fails the gate, not the application check solely for coverage. |
| Overall result | `passed`, `failed`, `cancelled`, or `skipped` | Build/test failures fail the application check; coverage alone does not. Setup/infrastructure failures remain visible. |

## Coverage Report

| Field | Type | Constraints |
|---|---|---|
| Application | `frontend` or `backend` | Reports cannot be combined across applications. |
| Metric | Line coverage percentage | The feature's enforced minimum is 80%. |
| Report format | Cobertura for backend; machine-readable Vitest output for frontend | Stored as a distinct CI artifact. |
| Included code | Application production/source files | Frontend includes source files regardless of whether tests imported them. Backend includes the established production assemblies. |
| Validation | Valid, missing or invalid | Missing, empty/unparseable, nonnumeric or out-of-range reports fail the gate for selected applications. |
| Gate input | Unrounded percentage and report status | Exposed as application job outputs; display rounding must not affect threshold decisions. |

## Relationships and State Transitions

- One workflow run has one `frontend` check and one `backend` check; either can be unselected for a PR.
- Each selected check attempts its own independent coverage report; reports are never merged across applications.
- `ci-gate` depends on classification and both jobs. It passes only if classification succeeds, each selected job succeeds with valid coverage at least 80%, and unselected jobs are skipped. A selected job failure, cancellation, unexpected skip or unavailable/invalid coverage fails the gate.
- The gate writes both application rows to its summary and log before returning its final result; intentional skips show coverage as not applicable.
