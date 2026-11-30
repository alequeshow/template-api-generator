---
description: "Implementation tasks for the repository README feature"
---

# Tasks: Add Repository README

**Input**: Design documents from `specs/001-add-repository-readme/`

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `quickstart.md`

**Tests**: No test-authoring tasks are included; the feature specification does not request tests or a TDD workflow. Final validation uses the checks in `quickstart.md`.

**Organization**: Tasks are grouped by user story so each story can be implemented and checked as an increment.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel on a different file without depending on incomplete tasks
- **[Story]**: User story this task belongs to; setup, foundational, and polish tasks have no story label
- Every task names its target file

## Path Conventions

- Repository root: `README.md`
- Feature artifacts: `specs/001-add-repository-readme/`
- Existing guides and examples are linked from their current repository paths; they are not modified by this feature.

## Phase 1: Setup

**Purpose**: Project initialization and shared infrastructure.

No setup tasks are needed for this documentation-only feature.

---

## Phase 2: Foundational

**Purpose**: Blocking prerequisites required before user-story work.

No foundational tasks are needed; the feature adds one static Markdown document and uses existing repository guidance.

---

## Phase 3: User Story 1 - Understanding the Repository (Priority: P1)

**Goal**: Explain the repository's dual role and help newcomers locate its major areas and in-depth architecture documentation.

**Independent Test**: A newcomer can identify the repository's purpose and locate the architecture guide from `README.md`.

### Implementation for User Story 1

- [X] T001 [US1] Create the introduction in `README.md`, explaining that the repository is both a working reference template and a starting point for JSON-schema-generated domain solutions.
- [X] T002 [US1] Add a concise project map and links in `README.md` for the backend, frontend, shared/reference assets, supporting development and sample resources, `.agents/project-structure.md`, and `.agents/README.md`.

**Checkpoint**: A newcomer can understand the repository's purpose and continue to the architecture and contributor guidance.

---

## Phase 4: User Story 2 - Getting Started and Using the Template (Priority: P1)

**Goal**: Provide distinct next steps for running the reference application locally and generating a customized solution.

**Independent Test**: A developer can follow the local-use references to prerequisites, safe configuration examples, backend/frontend instructions, and can separately locate the schema-based generation guidance.

### Implementation for User Story 2

- [X] T003 [US2] Add a local getting-started section in `README.md` listing .NET 9, Docker Compose, and Node.js/npm prerequisites; refer to `.env_template` and `src/Template.Frontend/Template.Frontend.React/.env.example` without exposing secrets; describe the API URL `http://localhost:5203`, the backend start command `docker compose up --build`, and link to `src/Template.Frontend/Template.Frontend.React/README.md` for frontend setup.
- [X] T004 [US2] Add a separate solution-generation section in `README.md` linking to `.agents/skills/generate-project/SKILL.md`, `.agents/skills/schema-mapper/SKILL.md`, and `sample-schemas/`, making clear generation is not required to run the reference application.

**Checkpoint**: Local application use and schema-based generation are clearly separate and each points to existing detailed guidance.

---

## Phase 5: User Story 3 - Following the Spec Kit Workflow (Priority: P2)

**Goal**: Show contributors where to start and how to proceed through the repository's Spec Kit workflow.

**Independent Test**: A contributor can identify `/speckit-specify`, the ordered follow-up skills, and the official Spec Kit project link from `README.md`.

### Implementation for User Story 3

- [X] T005 [US3] Add a Spec Kit contributor section in `README.md` summarizing `/speckit-specify`, `/speckit-clarify`, `/speckit-plan`, `/speckit-checklist`, `/speckit-tasks`, `/speckit-analyze`, `/speckit-implement`, and `/speckit-converge` in the sequence documented by `.agents/README.md`, with a link to `https://github.com/github/spec-kit`.

**Checkpoint**: A contributor can start the repository-specific feature process and find the official Spec Kit reference.

---

## Phase 6: User Story 4 - Finding a Live Example (Priority: P3)

**Goal**: Direct visitors to the author's personal site built using the template.

**Independent Test**: A visitor can locate and follow the `https://alequeshow.dev` link in `README.md`, which identifies the site as the author's template-built personal site.

### Implementation for User Story 4

- [X] T006 [US4] Add a clearly attributed link to `https://alequeshow.dev` in `README.md`, identifying it as the author's personal site created using the template.

**Checkpoint**: The live example is discoverable and described accurately.

---

## Phase 7: Polish and Cross-Cutting Concerns

**Purpose**: Verify documentation accuracy, link integrity, and formatting across the completed README.

- [X] T007 Review every internal link in `README.md` against the repository paths named in `.agents/README.md`, `specs/001-add-repository-readme/research.md`, and `specs/001-add-repository-readme/quickstart.md`; verify the Spec Kit and personal-site URLs match their intended destinations and confirm no secret values are included.

---

## Dependencies and Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No tasks; no setup dependency.
- **Foundational (Phase 2)**: No tasks; no shared infrastructure dependency.
- **User Stories (Phases 3-6)**: Implement in priority order. Story tasks modify the same `README.md`, so keep them sequential to avoid conflicting edits.
- **Polish (Phase 7)**: Depends on all README story tasks being complete.

### User Story Dependencies

- **User Story 1 (P1)**: Starts immediately; creates the README foundation.
- **User Story 2 (P1)**: Follows User Story 1 because it adds distinct sections to the same `README.md`.
- **User Story 3 (P2)**: Follows the earlier README sections to avoid concurrent edits to the same file.
- **User Story 4 (P3)**: Follows the earlier README sections to avoid concurrent edits to the same file.

### Parallel Opportunities

- No implementation tasks are marked `[P]`: all story implementation tasks target the same `README.md`.
- Link, URL, and secret-value review in T007 can be performed as one consolidated review after the story sections are complete.

## Parallel Example: User Story 1

User Story 1 tasks both update `README.md`, so do not run them concurrently. Complete T001 before T002, then check the story's independent test criterion.

## Implementation Strategy

### MVP First (User Story 1)

1. Complete T001-T002 to create a useful repository introduction and project map.
2. Validate that a newcomer can identify the repository's purpose and find the architecture guide.
3. Continue with User Story 2 to provide the local-use and generation entry points needed for practical onboarding.

### Incremental Delivery

1. Complete User Story 1 for repository orientation.
2. Add User Story 2 for local use and solution generation.
3. Add User Story 3 for the Spec Kit contributor workflow.
4. Add User Story 4 for the live example.
5. Complete T007 to validate links and safe configuration guidance.
