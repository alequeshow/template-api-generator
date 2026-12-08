# Implementation Plan: Frontend and Backend CI Workflows

**Branch**: `004-frontend-backend-ci` | **Date**: 2026-12-08 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/004-frontend-backend-ci/spec.md`

## Summary

Add a GitHub Actions workflow with separate frontend and backend jobs and a stable aggregate gate. Pull requests select jobs from changed paths, including shared workflow changes; pushes to `main` always run both. Each job builds and tests its application, independently reports line coverage, and fails if its coverage report is missing or below 80%. The workflow does not publish or deploy.

## Technical Context

**Language/Version**: C#/.NET 10; TypeScript 5; Node.js 22 LTS for the Next.js 16 frontend (CI baseline; the repository currently does not pin Node).

**Primary Dependencies**: GitHub Actions; .NET 10 SDK, xUnit, `coverlet.collector` 10.1.1 and ReportGenerator for backend report merging; npm, Next.js 16, Vitest 4 and `@vitest/coverage-v8` for frontend coverage.

**Storage**: N/A.

**Testing**: Backend xUnit projects in `tests/Template.Api.Tests`, `tests/Template.Application.Tests`, and `tests/Template.Security.Tests`; frontend Vitest tests. Backend uses `tests/coverage.runsettings` and `tests/validate-coverage.ps1`; frontend needs coverage provider configuration and an 80% line threshold.

**Target Platform**: GitHub-hosted Ubuntu runner; local validation uses the installed .NET 10 SDK, Node.js 22, npm, and PowerShell.

**Project Type**: Mixed web application repository (Next.js frontend and .NET backend) with GitHub Actions CI configuration.

**Performance Goals**: Run application jobs independently and in parallel. No CI duration target is specified.

**Constraints**: PR checks are scoped to affected paths; pushes to `main` always run both application checks. Each coverage threshold is 80% line coverage and is evaluated independently. Coverlet's VSTest collector must run in VSTest mode, not Microsoft Testing Platform v2. No deployment, publication, or release steps.

**Scale/Scope**: One workflow, change detection and aggregate gate, three existing backend test projects, the React frontend's build and unit-test suite, and the respective coverage reports.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle / constraint | Check |
|---|---|
| Layered architecture and contracts | Pass. CI validates existing backend/frontend projects; it does not alter application contracts or architecture. |
| Generator integrity | Pass. The checks run against the repository's existing solution and frontend template. No generated-solution boundaries change. |
| Authentication and security boundaries | Pass. CI needs no application credentials, and no secret-bearing configuration is introduced. Actions permissions should be read-only unless a specific reporting step requires otherwise. |
| Accessible, consistent UI | N/A. No UI behavior or visuals change. |
| Evidence-based verification | Pass. Workflow selection, build/test failure, missing report, and both sides of each 80% threshold are explicit validation cases. |
| Project constraints | Pass. The design uses the existing .NET solution and Next.js frontend and introduces no deployment or release behavior. |

**Pre-design gate**: PASS. No constitution exception is required.

## Design Decisions

- Keep change detection and both application jobs in one workflow. The PR change-detection job emits frontend/backend booleans; shared CI workflow changes select both. The application jobs are conditional on those outputs for pull requests and unconditional for pushes to `main`.
- Add an always-running `ci-gate` depending on both application jobs. Require this stable check rather than a path-filtered workflow/job, so unrelated-only PRs do not leave a required status pending. The gate succeeds for deliberately skipped jobs and fails for failed or cancelled application jobs.
- Define explicit path groups: frontend paths under `src/Template.Frontend/**`; backend project and test paths under `src/Template.Api/**`, `src/Template.Application/**`, `src/Template.Contract/**`, `src/Template.DatabaseFactory/**`, `src/Template.Infrastructure/**`, `src/Template.Model/**`, `src/Template.Repository/**`, `src/Template.Security/**`, and `tests/**`; backend solution/build inputs include `ApiGenerator.sln`, `global.json`, `Directory.Build.*`, `Directory.Packages.props`, `NuGet.Config`, and `tests/coverage.runsettings`. The workflow file itself selects both jobs. Documentation-only changes do not select either.
- Build and test the complete .NET solution in the backend job. Collect Cobertura reports from the test projects, merge the reports, then use the existing validator against the merged backend report. Preserve the expected production assembly set (`Template.Api`, `Template.Application`, and `Template.Security`) and keep the denominator limited to those production assemblies.
- Use the Vitest v8 provider for the frontend, explicitly include first-party `.ts`/`.tsx` modules under `app/` and `src/` plus root `proxy.ts` so unimported source files do not silently disappear from the denominator, emit text summary plus machine-readable reports, and configure a project-wide 80% line threshold. Explicitly check for the expected summary report after Vitest; a missing report is a failure, not a skipped threshold check.
- Publish coverage report artifacts and put measured coverage and build/test status in the corresponding job log/summary. Do not combine frontend and backend percentages.
- Use read-only workflow token permissions and no secrets, publishing, or deployment steps.

**Post-design gate**: PASS. The separate jobs, gate, and report outputs preserve the constitution's boundaries; no exception is needed.

## Project Structure

### Documentation (this feature)

```text
specs/004-frontend-backend-ci/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
└── contracts/
    └── ci-checks.md
```

### Source Code (repository root)

```text
.github/
└── workflows/
    └── ci.yml                         # New combined workflow, change routing and checks

src/
├── Template.Api/
├── Template.Application/
├── Template.Contract/
├── Template.DatabaseFactory/
├── Template.Frontend/
│   ├── Template.Frontend.React/       # Next.js/Vitest; configure coverage here
│   └── Template.MonsterAdmin/         # Frontend assets
├── Template.Infrastructure/
├── Template.Model/
├── Template.Repository/
└── Template.Security/

tests/
├── Template.Api.Tests/
├── Template.Application.Tests/
├── Template.Security.Tests/
├── coverage.runsettings
└── validate-coverage.ps1
```

**Structure Decision**: Keep application code and existing tests in their current directories. Add one workflow under `.github/workflows/`; adjust frontend Vitest configuration/dependencies and backend coverage orchestration only as needed to meet this contract.

## Complexity Tracking

No constitution violations; no additional architectural complexity requires justification.
