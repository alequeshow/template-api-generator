# Research: Frontend and Backend CI Workflows

## Decisions

### Workflow selection and branch protection

**Decision**: Use one workflow with a change-detection job, separately conditional `frontend` and `backend` jobs, and an always-running `ci-gate`. Pull requests select jobs by path; pushes to `main` select both. Make the aggregate gate the stable required status check.

**Rationale**: GitHub documents that a workflow skipped by branch/path filtering can leave its associated required check pending. A single workflow can run on every relevant pull request and report success through the gate even when both application jobs are intentionally skipped. The aggregate check also gives maintainers one stable status while retaining distinct application-level outcomes.

**Alternatives considered**:
- Two workflows filtered with `paths`: simpler, but skipped required workflows can remain pending and cannot share a gate job.
- Always run both checks on every PR: simpler, but violates the requirement to skip unrelated application checks.
- Separate frontend/backend workflows plus a mirror status workflow: more configuration and a less direct gate than one workflow.

### Change classification

**Decision**: Match frontend source/assets and its project files to the frontend job; match backend source, all backend tests, solution and .NET test/coverage configuration to the backend job. A change to the CI workflow itself matches both. Documentation-only changes match neither.

**Rationale**: The affected project paths correspond to the existing repository structure. Keeping path classification inside the workflow avoids making the overall workflow itself path-skipped.

**Alternatives considered**:
- Broadly match every source/configuration file to both jobs: reliable but runs unrelated checks.
- Maintain independent workflow-level path filters: less expressive for a shared aggregate status.

### Backend coverage

**Decision**: Retain `coverlet.collector` and existing runsettings. Run tests in VSTest mode, merge Cobertura reports, and extract structurally validated coverage for the gate. The gate fails for missing reports, missing expected assemblies or no executable production lines, and enforces 80%. Keep coverage scoped to the existing expected production assemblies and preserve local validator behavior unless a reporting mode is explicitly selected.

**Rationale**: The repository already references `coverlet.collector` in all three test projects, and its validator already checks the three production assemblies and a configurable minimum. Coverlet's VSTest documentation says the collector does not provide report merging or threshold validation itself and is incompatible with Microsoft Testing Platform v2; a merge and validation step is therefore needed, with VSTest mode preserved.

**Alternatives considered**:
- Replace the collector with `coverlet.msbuild`: would change existing coverage infrastructure without a feature need.
- Threshold each test project separately: stricter than the requested backend-application aggregate and can skew results for small projects.
- Publish coverage only to a third-party service: adds an external dependency and is unnecessary for visible CI reporting.

### Frontend coverage

**Decision**: Use the Vitest v8 coverage provider, explicitly include first-party `.ts`/`.tsx` modules under `app/` and `src/` plus root `proxy.ts`, and emit text and machine-readable reports. Remove the Vitest threshold and expose coverage/report status for independent enforcement by the gate; an absent or invalid summary blocks the gate, not the application job solely because of coverage.

**Rationale**: Vitest supports v8 and defaults to including only files imported during tests. An explicit source include avoids omitting untested application modules. Centralizing threshold enforcement prevents a passing test run from failing solely due to coverage.

**Alternatives considered**:
- Istanbul provider: supported but not necessary for this project.
- Threshold only the files touched by tests: does not enforce the requested application-wide minimum.
- Use coverage solely for a visual summary: does not fail a check below the required minimum.

### Reporting and deployment boundary

**Decision**: Pass each application's unrounded coverage and report status as job outputs, retain separate artifacts when available, and enforce independent 80% thresholds only in `ci-gate`. The gate emits a table for both applications in its log and summary, including skipped and invalid-report states, before deciding success or failure. Use read-only token permissions and omit release/deploy/publish steps.

**Rationale**: The spec requires visible, independently evaluated results and explicitly excludes deployment.

**Alternatives considered**:
- Combine the two percentages: could allow one application's coverage to compensate for the other.
- Require external reporting credentials: unnecessary for GitHub Actions logs and artifacts.

## Verified Repository Context

- Backend test projects are `tests/Template.Api.Tests`, `tests/Template.Application.Tests`, and `tests/Template.Security.Tests`; each references `coverlet.collector` 10.1.1 and Microsoft.NET.Test.Sdk 18.12.0.
- `tests/coverage.runsettings` emits Cobertura and includes `Template.Api`, `Template.Application`, and `Template.Security`.
- `tests/validate-coverage.ps1` currently checks the three assemblies together, calculates line coverage, and fails below its default 80% or when the report/production lines are missing.
- The frontend is a private Next.js 16 / React 19 app with Vitest 4 and an existing v8 coverage configuration. Its current line threshold must be removed from application-level enforcement.
- `.github/workflows/ci.yml` currently contains the classifier, application checks and gate; the gate currently checks job results but does not evaluate coverage or report a table.

## Sources

- GitHub Actions workflow syntax: https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax
  - Workflow path-filtering behavior and pending status checks when workflows are skipped.
- GitHub required status checks troubleshooting: https://docs.github.com/en/pull-requests/how-tos/merge-and-close-pull-requests/troubleshooting-required-status-checks
  - Required check behavior when workflows or jobs are skipped.
- Vitest coverage configuration: https://vitest.dev/config/coverage
  - Supported providers, `include`, report directory/reporters, and line thresholds.
- Vitest coverage guide: https://vitest.dev/guide/coverage
  - Coverage setup and CI use.
- Coverlet VSTest integration: https://github.com/coverlet-coverage/coverlet/blob/master/Documentation/VSTestIntegration.md
  - VSTest collector requirements, report output, lack of merging/threshold support, and MTP v2 incompatibility.
