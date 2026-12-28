# CI Validation Quickstart

This guide validates the frontend and backend checks locally and describes the pull-request routing scenarios to verify in GitHub Actions. No secrets or deployment credentials are required.

**Status**: The commands and local validation record below describe the converged implementation. Application jobs report coverage without enforcing 80%; `ci-gate` performs the independent threshold and status checks.

## Prerequisites

- .NET 10 SDK
- Node.js 22 LTS and npm
- PowerShell
- ReportGenerator .NET global tool for merging backend Cobertura reports

Install ReportGenerator if it is not already available:

```powershell
dotnet tool install --global dotnet-reportgenerator-globaltool
```

## Backend build, tests, and coverage

Run from the repository root:

```powershell
dotnet restore ApiGenerator.sln
dotnet build ApiGenerator.sln --no-restore
foreach ($project in @("Template.Api.Tests", "Template.Application.Tests", "Template.Security.Tests")) {
    dotnet test --project "tests/$project/$project.csproj" --no-build --no-restore -- --coverlet --results-directory "$PWD/artifacts/backend-test-results/$project"
}
reportgenerator "-reports:artifacts\backend-test-results\**\coverage.cobertura*.xml" "-targetdir:artifacts\backend-coverage" "-reporttypes:Cobertura;TextSummary"
pwsh tests\validate-coverage.ps1 -ReportPath artifacts\backend-coverage\Cobertura.xml -MinimumCoverage 80
```

Expected result: all backend test projects pass and ReportGenerator produces a merged Cobertura report. Default validator mode prints backend line coverage and succeeds only at or above 80%. For reporting-only mode used by CI, pass `-ReportingMode -GitHubOutput $env:GITHUB_OUTPUT`; low coverage remains a report, and missing or invalid reports are emitted as unavailable/invalid statuses without making the validator fail.

## Frontend build, tests, and coverage

Run from `src\Template.Frontend\Template.Frontend.React`:

```powershell
npm ci
npm run build
npm run test:coverage
if (-not (Test-Path -LiteralPath "coverage\coverage-summary.json")) { throw "Frontend coverage summary is missing." }
```

Expected result: Next.js builds; Vitest runs the unit suite and writes text and machine-readable coverage reports. The frontend job and final command report missing coverage without adding a coverage-only threshold failure; `ci-gate` compares the exact covered/total result independently.

## Workflow jobs and artifacts

The workflow runs `changes` for pull requests and pushes to `main`. The `frontend` and `backend` jobs run only when selected by the classifier, and the always-running `ci-gate` is the stable aggregate status for branch protection. The workflow token has read-only `contents` and `pull-requests` permissions.

| Job | Coverage report | Artifact |
|---|---|---|
| `frontend` | Text, `coverage-summary.json`, and LCOV under `src\Template.Frontend\Template.Frontend.React\coverage` | `frontend-coverage` |
| `backend` | Merged `Cobertura.xml` and `Summary.txt` under `artifacts\backend-coverage` | `backend-coverage` |

Each selected application job reports build/test outcomes and a coverage status/value. Coverage-only failures do not fail the application job. `ci-gate` independently enforces 80% and produces the complete results table.

### Target gate verification after implementation

The gate summary and log must contain both application rows, with selection/job status, coverage and threshold outcome. Verify selected checks below, exactly at, and above 80%; mixed frontend/backend results; missing and invalid reports; failed or cancelled checks; unexpected selected skips; classification failure; and intentionally unselected jobs. Coverage is compared independently using unrounded values, and intentionally skipped rows show coverage as not applicable. Record actual commands and results after implementation; do not infer a live Actions result from local checks.

## Pull-request routing scenarios

Open or update pull requests with the following isolated changes and inspect the Actions run:

| Change | Expected application jobs |
|---|---|
| `src/Template.Frontend/**` only | `frontend` |
| `src/Template.Api/**`, `src/Template.Application/**`, `src/Template.Contract/**`, `src/Template.DatabaseFactory/**`, `src/Template.Infrastructure/**`, `src/Template.Model/**`, `src/Template.Repository/**`, `src/Template.Security/**`, or `tests/**` only | `backend` |
| Frontend and backend/test paths together | `frontend` and `backend` |
| `.github/workflows/ci.yml`, `ApiGenerator.sln`, `global.json`, `Directory.Build.*`, `Directory.Packages.props`, `NuGet.Config`, or `tests/coverage.runsettings` | `frontend` and `backend` |
| Documentation-only file | Neither; `ci-gate` succeeds |

Then push frontend-only and backend-only commits to `main` separately; each run must execute both application jobs. For selected jobs, verify the build/test result, independently measured coverage, 80% threshold outcome, and per-application coverage artifact. Verify no run starts a deployment or release.

## Local validation record (historical)

| Check | Result |
|---|---|
| `npm --prefix src\Template.Frontend\Template.Frontend.React ci` | Passed; lockfile is usable by CI. |
| Frontend build, lint, and typecheck | Passed. |
| Frontend `test:coverage` | Historical run: 60 tests passed; measured line coverage was 43.47%, and the then-current application-level 80% threshold failed. The converged implementation removes this application-level threshold and delegates it to `ci-gate`. |
| Backend restore, build, and unit tests | Passed; 68 tests passed. Local validation used .NET SDK 11.0.100 targeting `net10.0`; the workflow selects .NET 10. |
| Backend ReportGenerator and `tests\validate-coverage.ps1` | Passed at 91.3% line coverage (829/908 lines). |
| Prettier YAML/config check | Passed; workflow YAML parsed and formatted successfully. |
| Live pull-request/push routing, induced build/test failures, and a live missing-report job | Not run locally because these require GitHub Actions event/job execution. The path matrix above records the expected routing; the workflow validation steps fail on missing reports and failed build/test steps. |
| `pwsh tests\verify-ci-gate.ps1` | Passed; verified missing and malformed reports, below/at/above/near-boundary reporting cases, workflow gate/table contract, and absence of deployment operations. |
