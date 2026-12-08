# CI Validation Quickstart

This guide validates the frontend and backend checks locally and describes the pull-request routing scenarios to verify in GitHub Actions. No secrets or deployment credentials are required.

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
dotnet test ApiGenerator.sln --no-build --collect:"XPlat Code Coverage" --settings tests\coverage.runsettings --results-directory artifacts\backend-test-results -p:TestingPlatformDotnetTestSupport=false
reportgenerator "-reports:artifacts\backend-test-results\**\coverage.cobertura.xml" "-targetdir:artifacts\backend-coverage" "-reporttypes:Cobertura;TextSummary"
pwsh tests\validate-coverage.ps1 -ReportPath artifacts\backend-coverage\Cobertura.xml -MinimumCoverage 80
```

Expected result: all backend test projects pass, ReportGenerator produces a merged Cobertura report, and the validator prints backend line coverage and succeeds only at or above 80%. If the report is absent, unreadable, missing an expected production assembly, or has no executable production lines, validation fails.

## Frontend build, tests, and coverage

Run from `src\Template.Frontend\Template.Frontend.React`:

```powershell
npm ci
npm run build
npm run test:coverage
if (-not (Test-Path -LiteralPath "coverage\coverage-summary.json")) { throw "Frontend coverage summary is missing." }
```

Expected result: Next.js builds; Vitest runs the unit suite, writes a text summary and machine-readable coverage reports, and exits unsuccessfully if line coverage is below 80%. The final command explicitly fails if the expected summary report is missing.

## Workflow jobs and artifacts

The workflow runs `changes` for pull requests and pushes to `main`. The `frontend` and `backend` jobs run only when selected by the classifier, and the always-running `ci-gate` is the stable aggregate status for branch protection. The workflow token has read-only `contents` and `pull-requests` permissions.

| Job | Coverage report | Artifact |
|---|---|---|
| `frontend` | Text, `coverage-summary.json`, and LCOV under `src\Template.Frontend\Template.Frontend.React\coverage` | `frontend-coverage` |
| `backend` | Merged `Cobertura.xml` and `Summary.txt` under `artifacts\backend-coverage` | `backend-coverage` |

Each selected job adds its build, unit-test, and line-coverage outcome to the GitHub Actions job summary. Coverage is evaluated independently at 80%; missing reports fail the corresponding job.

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

## Local validation record

| Check | Result |
|---|---|
| `npm --prefix src\Template.Frontend\Template.Frontend.React ci` | Passed; lockfile is usable by CI. |
| Frontend build, lint, and typecheck | Passed. |
| Frontend `test:coverage` | 60 tests passed; measured line coverage was 43.47%, so the command correctly failed the 80% gate. The current frontend baseline must reach 80% before its CI job can pass. |
| Backend restore, build, and unit tests | Passed; 68 tests passed. Local validation used .NET SDK 11.0.100 targeting `net10.0`; the workflow selects .NET 10. |
| Backend ReportGenerator and `tests\validate-coverage.ps1` | Passed at 91.3% line coverage (829/908 lines). |
| Prettier YAML/config check | Passed; workflow YAML parsed and formatted successfully. |
| Live pull-request/push routing, induced build/test failures, and a live missing-report job | Not run locally because these require GitHub Actions event/job execution. The path matrix above records the expected routing; the workflow validation steps fail on missing reports and failed build/test steps. |
