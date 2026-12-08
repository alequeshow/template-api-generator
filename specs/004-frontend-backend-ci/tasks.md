---

description: "Implementation tasks for frontend and backend CI workflows"
---

# Tasks: Frontend and Backend CI Workflows

**Input**: Design documents from `specs/004-frontend-backend-ci/`

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/ci-checks.md`

**Tests**: Existing application suites remain the baseline. The pending convergence phase adds focused verification for the revised gate behavior.

**Organization**: Phases 1-6 record completed work under the original requirements. Their coverage-enforcement instructions are historical and superseded by Phase 7 and the revised spec and plan; keep their completion history, not their old behavior, as current intent.

## Phase 1: Setup

**Purpose**: Establish the shared GitHub Actions workflow entry point.

- [X] T001 Create `.github/workflows/ci.yml` with pull-request and push-to-`main` triggers, read-only token permissions, and separate `frontend` and `backend` job definitions.

---

## Phase 2: Foundational

**Purpose**: Provide the stable aggregate check required by all application validations.

- [X] T002 Add the always-running `ci-gate` job to `.github/workflows/ci.yml`; make it pass when application jobs are intentionally skipped and fail when a selected application job fails or is cancelled.

**Checkpoint**: The workflow entry point and stable aggregate status exist before application-specific routing and validation are added.

---

## Phase 3: User Story 1 - Validate changed application on a pull request (Priority: P1)

**Goal**: Run only the frontend and/or backend check selected by pull-request changes, and let unrelated-only changes pass through the stable gate.

**Independent Test**: Exercise PR changes under `src/Template.Frontend/**`, backend project or `tests/**` paths, both path groups, shared workflow/build configuration, and unrelated documentation; verify only the relevant application jobs run and `ci-gate` succeeds for skipped jobs.

### Implementation for User Story 1

- [X] T003 [US1] Implement pull-request path classification and conditional `frontend`/`backend` job selection in `.github/workflows/ci.yml`; classify `src/Template.Frontend/**` as frontend, `src/Template.Api/**`, `src/Template.Application/**`, `src/Template.Contract/**`, `src/Template.DatabaseFactory/**`, `src/Template.Infrastructure/**`, `src/Template.Model/**`, `src/Template.Repository/**`, `src/Template.Security/**`, and `tests/**` as backend, and `ApiGenerator.sln`, `global.json`, `Directory.Build.*`, `Directory.Packages.props`, `NuGet.Config`, `tests/coverage.runsettings`, and `.github/workflows/ci.yml` as shared; unrelated documentation selects neither job.

**Checkpoint**: Pull-request path changes select the intended application jobs without leaving the aggregate check pending.

---

## Phase 4: User Story 2 - Validate both applications on the main branch (Priority: P1)

**Goal**: Ensure every push to `main` runs both application checks, independent of changed paths.

**Independent Test**: Push a frontend-only change and a backend-only change to `main` in separate runs; verify both `frontend` and `backend` jobs run in each.

### Implementation for User Story 2

- [X] T004 [US2] Configure push-to-`main` selection in `.github/workflows/ci.yml` to run both application jobs unconditionally, bypassing pull-request path filtering.

**Checkpoint**: Both application jobs are selected for every push to `main`.

---

## Phase 5: User Story 3 - Review build, test, and coverage results (Priority: P1)

**Historical goal (superseded by Phase 7)**: Build and test each application, report its own coverage, and fail that application check when its coverage report is missing or below 80%.

**Historical independent test (superseded by Phase 7)**: Run frontend and backend checks with passing and failing build/test outcomes, coverage at and below 80%, and a missing report; verify each application's status, measured line coverage, and artifact are reported independently, with no cross-application coverage aggregation.

### Implementation for User Story 3

- [X] T005 [P] [US3] Add `@vitest/coverage-v8` and a `test:coverage` script to `src/Template.Frontend/Template.Frontend.React/package.json`, and update `src/Template.Frontend/Template.Frontend.React/package-lock.json` with the matching dependency lock.
- [X] T006 [US3] Configure `src/Template.Frontend/Template.Frontend.React/vitest.config.ts` to include first-party `.ts`/`.tsx` modules under `app/` and `src/` plus root `proxy.ts`, emit text and machine-readable coverage reports, and enforce an 80% line threshold.
- [X] T007 [US3] Configure the frontend job in `.github/workflows/ci.yml` to use Node.js 22, run `npm ci`, the frontend build, and `npm run test:coverage`; fail if `coverage/coverage-summary.json` is missing, report the result, and upload the frontend report artifact.
- [X] T008 [US3] Configure the backend job in `.github/workflows/ci.yml` to use .NET 10, restore/build `ApiGenerator.sln`, run its tests with the VSTest collector, `tests/coverage.runsettings`, and `-p:TestingPlatformDotnetTestSupport=false`, merge Cobertura reports with ReportGenerator, validate the merged report at 80% with `tests/validate-coverage.ps1`, report the result, and upload the backend report artifact.

**Historical checkpoint (superseded by Phase 7)**: Each selected application check independently reports build, unit-test, and line-coverage outcomes and fails on a missing or sub-80% report.

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Verify the implemented workflow and keep its documentation aligned with the results.

- [X] T010 [US1] [US2] [US3] Validate `.github/workflows/ci.yml` against frontend-only, backend-only, combined, shared-configuration, and unrelated pull-request changes and frontend-only and backend-only pushes to `main`; verify build and test failures, coverage at and below 80%, missing coverage reports, independent results and artifacts, `ci-gate` behavior, and the absence of deployment or release steps. Record the checks and outcomes, including any that could not be run and why.
- [X] T009 Align `specs/004-frontend-backend-ci/quickstart.md` with the final workflow job names, path groups, coverage reports, artifact outputs, and verification scenarios.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; creates the workflow entry point.
- **Foundational (Phase 2)**: Depends on Setup; the stable gate must exist before story routing is complete.
- **User Stories (Phases 3-5)**: Depend on the Foundational phase. The frontend and backend job configuration share `.github/workflows/ci.yml`, so edits to that file should be integrated sequentially.
- **Polish (Phase 6)**: Depends on the workflow behavior and outputs from the desired user stories; verify the workflow before aligning the quickstart.

### User Story Dependencies

- **User Story 1 (P1)**: Depends on Setup and Foundational; no application behavior dependency.
- **User Story 2 (P1)**: Depends on Setup and Foundational; its workflow-file edits should follow User Story 1's routing edits.
- **User Story 3 (P1)**: Depends on Setup and Foundational; its frontend coverage dependency/configuration can proceed in parallel with routing edits, while the two application job edits should be integrated sequentially in `.github/workflows/ci.yml`.

### Task Dependencies

- T002 depends on T001.
- T003 and T004 depend on T002; perform the shared workflow-file edits sequentially.
- T005 can run in parallel with T003 and T004 because it changes only the frontend package manifests.
- T006 depends on T005.
- T007 depends on T006 and the completed routing edits in T003-T004.
- T008 depends on T007 so the shared workflow file is updated sequentially.
- T010 depends on T003-T008.
- T009 depends on T003-T008 and T010.

### Parallel Opportunities

- T005 can run in parallel with the pull-request and main-branch routing work (T003-T004).
- After T005 is complete, the Vitest configuration work (T006) can proceed independently of workflow-file edits, provided its dependency is available.
- The frontend and backend checks are independent at runtime and may run concurrently in GitHub Actions after routing selects them.
- Do not parallelize concurrent edits to `.github/workflows/ci.yml`; integrate those tasks sequentially to avoid conflicts.

### Parallel Execution Examples

- **User Story 1**: No within-story parallel tasks; T003 is the single pull-request routing change in `.github/workflows/ci.yml`.
- **User Story 2**: No within-story parallel tasks; T004 is the single main-branch selection change in `.github/workflows/ci.yml`.
- **User Story 3**: T005 package-manifest work can proceed while T003-T004 routing changes are implemented. Within the story, complete T005 before T006, then integrate T007 and T008 sequentially because both modify `.github/workflows/ci.yml`.

---

## Implementation Strategy

The following strategy records the initial implementation. Phase 7 is the current implementation work and overrides its application-level coverage gating.

### MVP First (User Story 1 with Minimum User Story 3 Checks)

1. Complete Setup and Foundational phases.
2. Implement User Story 1 routing and the minimum User Story 3 build, test, and independent coverage checks needed to make selected PR jobs meaningful.
3. Validate frontend-only, backend-only, shared, and unrelated PR changes, including build/test and coverage failures.
4. Implement User Story 2's unconditional selection on pushes to `main`.
5. Update the quickstart after validating each story against its independent test criteria.

### Incremental Delivery

1. Establish the workflow entry point and stable gate.
2. Add PR routing and verify frontend-only, backend-only, shared, and unrelated changes.
3. Add frontend and backend build/test/coverage behavior; verify their outcomes and artifacts independently.
4. Enable unconditional frontend and backend checks on `main`.
5. Align the quickstart with the implemented workflow.

---

## Notes

- `[P]` marks only work that can proceed alongside another task without editing the same file or depending on incomplete work.
- Story labels map implementation tasks to the P1 user stories in `spec.md`.
- The workflow must remain read-only and must not add deployment, publication, or release steps.

---

## Phase 7: Convergence - Centralized coverage gate

**Goal**: Application jobs report independent coverage without failing solely on coverage; `ci-gate` enforces the minimum and reports both application results.

**Independent test**: For each selected application, exercise passing and failing build/tests, coverage below, at and above 80%, and missing/invalid coverage. Verify application status, selection-aware gate result, both table rows in summary and log, and existing routing and artifacts.

- [X] T011 [US3] Update `src/Template.Frontend/Template.Frontend.React/vitest.config.ts` and `.github/workflows/ci.yml` to remove application-level frontend coverage threshold enforcement, preserve the existing source denominator and reports, and emit an unrounded coverage value derived from covered/total lines plus explicit valid/unavailable/invalid report status as job outputs; missing or low coverage alone must not fail the application job. Trace: FR-004, FR-006, FR-007, US3/AC3, US3/AC5 (contradicts).
- [X] T012 [US3] Adapt `tests/validate-coverage.ps1` and `.github/workflows/ci.yml` to extract backend coverage and report status without enforcing the threshold in the backend job; preserve the expected production assemblies, covered/total line calculation and existing local validator behavior unless an explicit reporting mode is selected. Emit an unrounded percentage and explicit status as job outputs; low or unavailable coverage alone must not fail the job. Trace: FR-005, FR-006, FR-007, US3/AC3, US3/AC5 (contradicts).
- [X] T013 [US3] Update coverage collection, report generation and artifact handling in `.github/workflows/ci.yml` so coverage-only failures remain visible to the gate without failing the application job solely for coverage; distinguish failed tests from coverage failures even for a combined test/coverage command, retain separate artifacts when available, and preserve genuine build, test, setup and infrastructure failures. Trace: FR-004, FR-005, FR-007, FR-008 (partial). Integrate after T011 and T012 because they share the workflow file.
- [X] T014 [US3] Update `ci-gate` in `.github/workflows/ci.yml` to consume classification, job results and coverage outputs; fail closed for failed classification, selected failed/cancelled/unexpectedly skipped jobs and missing, malformed, nonnumeric, out-of-range or below-80% coverage; compare each valid unrounded result independently and accept intentional skips only. Before exiting, write frontend and backend rows with selection/job status, coverage and threshold outcome to both the log and job summary, including failure states and unknown selection when classification fails. Trace: FR-006, FR-007, FR-008, US3/AC1-7 (partial). Depends on T011-T013.
- [X] T015 [US1] [US2] [US3] Add focused automated verification for the revised workflow and gate: below, exactly at and above 80%, near-boundary rounding, mixed application results, missing/invalid reports and outputs, selected/unselected skips, classification and build/test failures, cancellations, complete table output and unchanged PR/main routing. Verify coverage-only failures do not fail application jobs and that no deployment is introduced. Record commands and results, including any live GitHub Actions scenarios not run and why. Trace: FR-002-FR-009, SC-001-SC-006 (partial). Depends on T011-T014.
- [X] T016 [US3] Update `specs/004-frontend-backend-ci/quickstart.md` after implementation with accurate local reporting and gate-equivalent checks, artifacts, output table and verification evidence; preserve the historical local validation record as historical rather than current. Trace: FR-008, SC-005 (partial). Depends on T011-T015.

---

## Phase 8: Convergence

- [ ] T017 [US1] [US2] [US3] Expand `tests/verify-ci-gate.ps1` to exercise the remaining automated verification matrix: mixed application results, selected/unselected skips, classification and build/test failures, cancellations, complete table output, and unchanged pull-request/main routing. Trace: T015, FR-002-FR-009 (partial).
