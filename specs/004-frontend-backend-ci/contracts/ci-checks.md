# CI Check Contract

This contract describes the GitHub Actions status and coverage outputs visible to contributors. It is not an application API contract.

## Events and job selection

| Event / changed paths | Frontend job | Backend job | Aggregate gate |
|---|---:|---:|---|
| Pull request changes only `src/Template.Frontend/**` | Run | Skip | Pass if selected checks pass |
| Pull request changes only backend source or `tests/**` | Skip | Run | Pass if selected checks pass |
| Pull request changes both application areas | Run | Run | Pass only if both pass |
| Pull request changes shared CI workflow/build configuration affecting both | Run | Run | Pass only if both pass |
| Pull request changes unrelated files only | Skip | Skip | Pass |
| Push to `main`, regardless of changed paths | Run | Run | Pass only if both pass |

The workflow itself must start for relevant pull requests so the aggregate gate can report a result. The application jobs, rather than the workflow trigger, are filtered by changed paths.

## Application job behavior

Each selected job reports build, unit-test, and line-coverage outcomes. Build/test errors fail the application job; coverage below 80% or unavailable/invalid coverage alone does not. Setup and infrastructure errors remain visible failures. A job exposes an unrounded coverage value and explicit report status for the gate; missing or invalid reports must not be represented as valid coverage.

The backend report represents the configured backend production assemblies. The frontend report covers the React application's source. Their percentages are assessed independently and must never be combined.

## Status and artifacts

- `frontend` and `backend` are separate application-level check results.
- `ci-gate` is the stable aggregate check intended for branch protection. Skipped application jobs are acceptable only when change classification excludes them.
- The gate fails if classification fails; a selected job fails, is cancelled or unexpectedly skips; or its coverage is missing, invalid, or below 80%. It compares valid unrounded values independently and passes at exactly 80%.
- Before returning its status, the gate writes a table to its log and job summary with frontend and backend rows, selection/job status, coverage and threshold outcome. Intentionally skipped jobs show coverage and threshold as not applicable.
- Each selected job uploads its own machine-readable coverage report when available. Coverage-only collection or artifact absence is reported to the gate and does not by itself fail the application job.
- No check may deploy, publish, or release either application.

## Change classification contract

- Frontend paths: `src/Template.Frontend/**`.
- Backend paths: backend project directories under `src/`, `tests/**`, `ApiGenerator.sln`, and root .NET build configuration.
- Changes to `.github/workflows/ci.yml` select both jobs.
- Documentation-only and unrelated assets select neither unless explicitly added to one of the application path groups in a reviewed change.
