# Tasks: Remove CI Node.js Deprecation Warnings

**Input**: Design documents from `/specs/007-update-ci-actions/`

**Prerequisites**: plan.md (required), spec.md (required), research.md, data-model.md, quickstart.md

**Scope**: Repository CI configuration in `.github/workflows/ci.yml`

**Organization**: Tasks are grouped by user story to keep the warning-removal change independently testable.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1)
- Every task includes an exact file path

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Establish the current workflow baseline before editing

- [X] T001 Record the affected action references and workflow structure in `.github/workflows/ci.yml`
- [X] T002 Review validation commands and expected coverage behavior in `specs/007-update-ci-actions/quickstart.md`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Confirm the repository validation surface is available

**CRITICAL**: Complete these checks before changing workflow action majors

- [X] T003 Verify the CI gate script exists and is runnable at `tests/verify-ci-gate.ps1`
- [X] T004 Confirm existing workflow triggers, permissions, inputs, artifact names, and paths are recorded from `.github/workflows/ci.yml`

**Checkpoint**: Baseline established; the workflow update can proceed without changing unrelated CI behavior

---

## Phase 3: User Story 1 - Run CI without deprecated-runtime warnings (Priority: P1) 🎯 MVP

**Goal**: Replace every named Node.js 20 action reference in the changes, frontend, and backend jobs while preserving existing CI inputs and behavior

**Independent Test**: Run a pull-request workflow with the changes, frontend, and backend jobs and confirm zero deprecation warnings for the five named action types while path selection, build, test, coverage, artifact, and CI-gate outcomes remain correct.

### Implementation for User Story 1

- [X] T005 [US1] Upgrade `actions/checkout` from `@v4` to `@v7` for the frontend job in `.github/workflows/ci.yml`
- [X] T006 [US1] Upgrade `actions/setup-node` from `@v4` to `@v7` while preserving `node-version`, `cache`, and `cache-dependency-path` in `.github/workflows/ci.yml`
- [X] T007 [US1] Upgrade `actions/upload-artifact` from `@v4` to `@v7` while preserving the `frontend-coverage` name, coverage path, and `if-no-files-found: warn` input in `.github/workflows/ci.yml`
- [X] T008 [US1] Upgrade `actions/checkout` from `@v4` to `@v7` for the backend job in `.github/workflows/ci.yml`
- [X] T009 [US1] Upgrade `actions/setup-dotnet` from `@v4` to `@v6` while preserving `dotnet-version: 10.0.x` in `.github/workflows/ci.yml`
- [X] T010 [US1] Upgrade `actions/upload-artifact` from `@v4` to `@v7` while preserving the `backend-coverage` name, artifact path, and `if-no-files-found: warn` input in `.github/workflows/ci.yml`
- [X] T011 [US1] Search `.github/workflows/ci.yml` and confirm no remaining `actions/checkout@v4`, `actions/setup-node@v4`, `actions/setup-dotnet@v4`, or `actions/upload-artifact@v4` references

**Checkpoint**: User Story 1 should be fully implemented and independently testable

---

## Phase 4: Polish & Cross-Cutting Concerns

**Purpose**: Validate warning removal and preservation of existing CI outcomes

- [X] T012 Run `pwsh -NoProfile -File tests/verify-ci-gate.ps1` from the repository root
- [X] T013 Run the backend validation commands from `specs/007-update-ci-actions/quickstart.md`, including restore, build, and test/coverage generation
- [X] T014 Run the frontend validation commands from `specs/007-update-ci-actions/quickstart.md`, including `npm ci`, build, and test coverage
- [ ] T015 Inspect an applicable pull-request workflow run and confirm that `paths-filter` executed and no Node.js 20 warnings name it, checkout, setup-node, setup-dotnet, or upload-artifact in `.github/workflows/ci.yml`
- [ ] T016 Confirm changes-job selection outputs, frontend/backend build status, test status, coverage threshold, CI gate, and coverage artifacts remain correct for the workflow in `.github/workflows/ci.yml`
- [X] T017 [US1] Verify upstream v4 runtime and filter input/output compatibility, then upgrade `dorny/paths-filter` from `@v3` to `@v4` without changing filters or selection logic in `.github/workflows/ci.yml`
- [X] T018 Verify the `paths-filter@v4` reference and unchanged workflow configuration, validate YAML with available tooling, and run `pwsh -NoProfile -File tests/verify-ci-gate.ps1`
- [ ] T019 Where suitable GitHub Actions runs are available, verify single-application pull-request selection and both-application `main` push selection for `.github/workflows/ci.yml`; record run links and outcomes

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; starts immediately
- **Foundational (Phase 2)**: Depends on Setup completion; blocks workflow edits
- **User Story 1 (Phase 3)**: Depends on Foundational completion
- **Polish (Phase 4)**: Depends on completion of User Story 1

### User Story Dependencies

- **User Story 1 (P1)**: Can start after Foundational; no dependency on another user story

### Within User Story 1

- T005-T010 update `.github/workflows/ci.yml`; perform them sequentially to avoid overlapping edits
- T011 verifies all action-reference replacements
- T017 covers the subsequently reported `paths-filter` warning; T018 verifies the update locally.
- T012-T016 and T019 validate the workflow locally and in GitHub Actions; hosted checks remain pending until suitable runs can be inspected.

---

## Parallel Opportunities

- T001-T002 can be reviewed independently, but T003-T004 establish the same baseline.
- No implementation task is marked `[P]` because all user-story implementation tasks edit the same workflow file.
- T013 and T014 can run in parallel after T011 because they independently target the backend and frontend validation surfaces.
- T015-T016 require an applicable pull-request run to finish before log and artifact review. T019 requires suitable additional runs.

---

## Parallel Example: User Story 1

```text
T013: Backend restore/build/test/coverage in the repository
T014: Frontend npm ci/build/test coverage in src/Template.Frontend/Template.Frontend.React
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1: Setup
2. Complete Phase 2: Foundational
3. Complete Phase 3: User Story 1
4. **STOP and VALIDATE**: Run T011-T019 as applicable and inspect changes and frontend/backend results
5. Deploy/demo the warning-free workflow change when validation passes

### Incremental Delivery

1. Establish and verify the existing CI baseline
2. Update the five action types in the single workflow file
3. Search for deprecated majors
4. Run local repository and application checks
5. Verify GitHub Actions logs and retained artifacts
