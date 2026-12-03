# Tasks: Backend Unit Tests

**Input**: Design documents from `/specs/002-backend-unit-tests/`

**Prerequisites**: plan.md (required), spec.md (required for user stories), research.md, data-model.md, contracts/

**Tests**: Test tasks are included because the feature specification explicitly requires xUnit test projects, behavior coverage, and combined coverage validation.

**Organization**: Tasks are grouped by user story so each story can be implemented and verified independently.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (US1-US4)
- Include exact file paths in task descriptions

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Add the test-project structure and shared coverage configuration

- [X] T001 Create the test project directories `tests/Template.Api.Tests/`, `tests/Template.Application.Tests/`, and `tests/Template.Security.Tests/` at the repository root
- [X] T002 [P] Create `tests/Template.Api.Tests/Template.Api.Tests.csproj` targeting `net9.0` with xUnit, Moq, VSTest, Coverlet collector, and Microsoft.AspNetCore.TestHost references
- [X] T003 [P] Create `tests/Template.Application.Tests/Template.Application.Tests.csproj` targeting `net9.0` with xUnit, Moq, VSTest, and Coverlet collector references
- [X] T004 [P] Create `tests/Template.Security.Tests/Template.Security.Tests.csproj` targeting `net9.0` with xUnit, Moq, VSTest, and Coverlet collector references
- [X] T005 Create `tests/coverage.runsettings` with Assembly filters limited to `Template.Api`, `Template.Application`, and `Template.Security` and with test/compiler/build-output exclusion
- [X] T006 Add all three test projects to `ApiGenerator.sln` under a `tests` solution folder with correct project references to `src/Template.Api/Template.Api.csproj`, `src/Template.Application/Template.Application.csproj`, and `src/Template.Security/Template.Security.csproj`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Establish reusable test conventions that all user stories depend on

**CRITICAL**: No user-story implementation should begin until these conventions and project references compile

- [X] T007 Reference `Template.Application`, `Template.Contract`, `Template.Model`, `Template.Repository`, and `Template.Infrastructure` as needed from `tests/Template.Application.Tests/Template.Application.Tests.csproj`
- [X] T008 Reference `Template.Api`, `Template.Application`, and `Template.Contract` as needed from `tests/Template.Api.Tests/Template.Api.Tests.csproj`
- [X] T009 Reference `Template.Security` and `Template.Infrastructure` as needed from `tests/Template.Security.Tests/Template.Security.Tests.csproj`
- [X] T010 [P] Add test-base conventions for xUnit `Fact`/`Theory`, cancellation tokens, and async assertions in `tests/Template.Application.Tests/`
- [X] T011 [P] Add test-host conventions and ephemeral test authentication configuration in `tests/Template.Api.Tests/`
- [X] T012 [P] Add ephemeral JWT signing and test configuration conventions in `tests/Template.Security.Tests/`
- [X] T013 Verify the three test projects restore and compile against the existing production projects before story-specific tests are added
- [X] T014 Document independent test commands and combined coverage collection in `specs/002-backend-unit-tests/quickstart.md` if package or SDK details differ during implementation

**Checkpoint**: Foundation ready; application, security, API, and generator work can proceed independently

---

## Phase 3: User Story 1 - Verify Application and Security Behavior (Priority: P1) MVP

**Goal**: Isolate and verify existing application workflows and security behavior using real handlers/services with mocked replaceable dependencies

**Independent Test**: Run `dotnet test tests/Template.Application.Tests/Template.Application.Tests.csproj` and `dotnet test tests/Template.Security.Tests/Template.Security.Tests.csproj` without MongoDB or network services

- [X] T015 [P] [US1] Add `tests/Template.Application.Tests/Handlers/UserQueryHandlerTests.cs` covering single-item and collection mapping for `Id`, `UserId.Identifier`, `Name.FirstName`, `Name.LastName`, `Email.Value`, and `ActiveInfo` using Moq `IRepository<Model.User, string>`
- [X] T016 [P] [US1] Add `tests/Template.Application.Tests/Handlers/UserCommandHandlerTests.cs` covering registration/create mapping, update mapping, delete, missing-user behavior, and repository interactions
- [X] T017 [P] [US1] Add `tests/Template.Application.Tests/Handlers/StatusQueryHandlerTests.cs` covering status single-item and collection mapping and missing-item behavior
- [X] T018 [P] [US1] Add `tests/Template.Application.Tests/Handlers/StatusCommandHandlerTests.cs` covering create, update, delete, missing status, and unsupported operations
- [X] T019 [P] [US1] Add `tests/Template.Application.Tests/Validators/UserValidatorTests.cs` covering valid identifiers, emails, first names, last names, and the existing uniqueness/failure contract with mocked repository dependencies
- [X] T020 [P] [US1] Add `tests/Template.Application.Tests/Security/UserRegistrationServiceTests.cs` covering successful credential registration and relevant invalid or dependency-failure behavior
- [X] T021 [P] [US1] Add `tests/Template.Application.Tests/Security/AuthenticationServiceTests.cs` covering sign-in, refresh, revoke, inactive-user rejection, invalid credentials, and mocked password/token/repository interactions
- [X] T022 [P] [US1] Add `tests/Template.Security.Tests/PasswordHasherTests.cs` verifying an encoded salt-plus-derived-hash validates its original password and rejects a different or malformed password where that behavior exists
- [X] T023 [P] [US1] Add `tests/Template.Security.Tests/TokenServiceTests.cs` covering signed access tokens, subject/email/token-id/issued-at claims, issuer/audience/expiration, refresh tokens, valid validation, and invalid/expired/signature-failure cases
- [X] T024 [US1] Run the application and security test projects independently and fix any test-only setup or contract mismatches

**Checkpoint**: User Story 1 is independently testable and app/security behavior is covered without live infrastructure

---

## Phase 4: User Story 2 - Verify API Behavior (Priority: P1)

**Goal**: Exercise existing HTTP route behavior through an in-process test host with real mappers/handlers and controlled collaborators

**Independent Test**: Run `dotnet test tests/Template.Api.Tests/Template.Api.Tests.csproj` and verify representative success and failure HTTP outcomes

- [X] T025 [P] [US2] Add `tests/Template.Api.Tests/Handlers/ApiHandlerTests.cs` covering argument errors, missing resources, unauthorized access, unexpected exceptions, and existing `IResult` mappings
- [X] T026 [P] [US2] Add `tests/Template.Api.Tests/Endpoints/AuthenticationMapperTests.cs` using TestHost to cover `/auth/register`, `/auth/token`, `/auth/token/refresh`, `/auth/token/revoke`, and `/auth/userinfo` success/failure outcomes
- [X] T027 [P] [US2] Add `tests/Template.Api.Tests/Endpoints/UserMapperTests.cs` using TestHost to cover collection/single GET, POST, PUT, and DELETE routes, including 400, 404, 401, and 409 behavior where applicable
- [X] T028 [P] [US2] Add `tests/Template.Api.Tests/Endpoints/StatusMapperTests.cs` using TestHost to cover collection/single GET, POST, PUT, and DELETE routes and existing error mappings
- [X] T029 [P] [US2] Add test authentication and authorization services to `tests/Template.Api.Tests/TestHost/` without production credentials or live infrastructure
- [X] T030 [P] [US2] Add HTTP/JSON fixtures and response assertions to `tests/Template.Api.Tests/` for existing `Result<T>`, `ErrorResult`, and entity DTO payload shapes
- [X] T031 [US2] Register real application handlers and mock-backed repositories in `tests/Template.Api.Tests/TestHost/` while preserving current endpoint authorization metadata
- [X] T032 [US2] Verify anonymous and authorized route behavior without starting MongoDB or an external network service
- [X] T033 [US2] Run `dotnet test tests/Template.Api.Tests/Template.Api.Tests.csproj` and correct route-host setup or response assertions
- [X] T034 [US2] Preserve the existing route contract in `specs/002-backend-unit-tests/contracts/backend-api-test-contract.md` and keep `POST /user` behavior unchanged without adding an authorization requirement

**Checkpoint**: User Story 2 is independently testable through the API test project

---

## Phase 5: User Story 3 - Maintain a Reliable Test Suite (Priority: P1)

**Goal**: Ensure the solution builds, test suites run consistently, frontend tests remain excluded, and combined coverage reaches at least 80%

**Independent Test**: Build `ApiGenerator.sln`, run all three test projects, merge Cobertura reports, and inspect aggregate coverage

- [X] T035 [US3] Restore and build `ApiGenerator.sln` with the three new test projects included and fix project-reference or package compatibility failures
- [X] T036 [P] [US3] Run `dotnet test tests/Template.Application.Tests/Template.Application.Tests.csproj --collect:"XPlat Code Coverage" --settings tests/coverage.runsettings --results-directory TestResults` and confirm no external infrastructure is required
- [X] T037 [P] [US3] Run `dotnet test tests/Template.Api.Tests/Template.Api.Tests.csproj --collect:"XPlat Code Coverage" --settings tests/coverage.runsettings --results-directory TestResults` and confirm no external infrastructure is required
- [X] T038 [P] [US3] Run `dotnet test tests/Template.Security.Tests/Template.Security.Tests.csproj --collect:"XPlat Code Coverage" --settings tests/coverage.runsettings --results-directory TestResults` and confirm no external infrastructure is required
- [X] T039 [US3] Merge the three Cobertura reports with ReportGenerator into `TestResults/Coverage/` and verify the combined `Template.Api`, `Template.Application`, and `Template.Security` executable production-line result is at least 80%
- [X] T040 [US3] Add or update a validation script or documented command in `specs/002-backend-unit-tests/quickstart.md` that fails when the combined line coverage is below 80%
- [X] T041 [US3] Verify test assemblies, frontend code, compiler-generated code, and build-output files are excluded from the coverage denominator
- [X] T042 [US3] Confirm no frontend test project or frontend test assets are created in `src/Template.Frontend/`, `tests/`, or `ApiGenerator.sln`
- [X] T043 [US3] Run `dotnet test ApiGenerator.sln --no-build` after a successful solution build and confirm all backend test projects pass
- [X] T044 [US3] If coverage remains below 80%, add meaningful behavior tests for uncovered paths rather than excluding production source or changing production code solely for tests

**Checkpoint**: The template solution is buildable, backend-only tests pass, and aggregate coverage is at least 80%

---

## Phase 6: User Story 4 - Preserve Testability in Generated Solutions (Priority: P1)

**Goal**: Make project generation and schema mapping produce solution-name-adapted backend test projects and entity behavior tests for frontend and API-only output

**Independent Test**: Manually review the two skill guides against the US4 acceptance scenarios and the procedure in `specs/002-backend-unit-tests/quickstart.md`; do not generate or run either solution variant for feature validation.

- [X] T045 [US4] Update `.agents/skills/generate-project/SKILL.md` to explicitly copy `tests/Template.Api.Tests/`, `tests/Template.Application.Tests/`, and `tests/Template.Security.Tests/` into generated `tests/{SolutionName}.*.Tests/`
- [X] T046 [US4] Update `.agents/skills/generate-project/SKILL.md` with namespace, assembly-name, project-reference, and `tests/coverage.runsettings` adaptation rules for `{SolutionName}`
- [X] T047 [US4] Update `.agents/skills/generate-project/SKILL.md` to include all three test projects in the generated `.sln` under a `tests` solution folder and preserve them with `--no-frontend`
- [X] T048 [US4] Update `.agents/skills/generate-project/SKILL.md` verification and summary output to identify generated backend test projects and per-entity tests without requiring an 80% generated coverage report; retain normal-generation build/test instructions
- [X] T049 [P] [US4] Update `.agents/skills/schema-mapper/SKILL.md` to generate `tests/{SolutionName}.Application.Tests/Handlers/{EntityName}QueryHandlerTests.cs` and `{EntityName}CommandHandlerTests.cs`
- [X] T050 [US4] Update `.agents/skills/schema-mapper/SKILL.md` to generate `tests/{SolutionName}.Api.Tests/Endpoints/{EntityName}MapperTests.cs` using TestHost and real generated handlers
- [X] T051 [US4] Update `.agents/skills/schema-mapper/SKILL.md` application test rules to mock `IRepository<{SolutionName}.Model.{EntityName}, string>` and cover create, update, delete, single, collection, missing, unsupported-operation, and representative required/optional/nested/collection behavior; require tests for other generated behavior-bearing backend classes for every entity without trivial data-container tests
- [X] T052 [US4] Update `.agents/skills/schema-mapper/SKILL.md` route test rules to cover collection/item GET, POST, PUT, and DELETE; assert status/payload/repository behavior; and preserve generated authorization metadata
- [X] T053 [US4] Update `.agents/skills/generate-project/SKILL.md` and `.agents/skills/schema-mapper/SKILL.md` to include schema-generated API/Application source if generated coverage is collected, without requiring a generated-solution coverage threshold
- [X] T058 [US4] Document a manual skill-review procedure in `specs/002-backend-unit-tests/quickstart.md` covering both frontend modes and every entity's generated behavior tests, without generating a solution

**Checkpoint**: Manual review confirms that both skills explicitly require the adapted test projects and per-entity behavior tests in both frontend modes; generated output has not been validated by this review.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Final documentation, validation, and cleanup

- [X] T059 [P] Verify package and SDK versions in all test `.csproj` files are compatible with the repository's .NET 9 target
- [X] T060 [P] Review test names and source folders for clear grouping under `tests/Template.Api.Tests/`, `tests/Template.Application.Tests/`, and `tests/Template.Security.Tests/`
- [X] T061 [P] Remove any generated artifacts, temporary coverage output, or test-only configuration that contains secrets or production credentials
- [X] T062 Validate `specs/002-backend-unit-tests/quickstart.md` commands against the final solution layout and coverage tooling
- [X] T063 Verify no production `.cs` or `.csproj` file was changed solely to enable testing
- [X] T064 Run final template build and test validation with `dotnet build ApiGenerator.sln --no-restore` and `dotnet test ApiGenerator.sln --no-build`
- [X] T065 Run final combined coverage validation and record the aggregate result and any genuine uncovered behavior limitation
- [X] T066 Manually review `.agents/skills/generate-project/SKILL.md` and `.agents/skills/schema-mapper/SKILL.md` against the US4 checklist in `specs/002-backend-unit-tests/quickstart.md`, including both frontend modes, every entity's behavior-bearing backend classes, and the prohibition on frontend tests

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; can start immediately
- **Foundational (Phase 2)**: Depends on Phase 1 and blocks all user stories
- **User Stories (Phase 3+)**: All depend on Phase 2 completion
  - US1 and US2 can proceed in parallel after foundation work
  - US3 depends on the test projects and suites from US1/US2
  - US4 depends on the shared test-project conventions and coverage setup
- **Polish (Phase 7)**: Depends on all desired user stories being complete

### User Story Dependencies

- **User Story 1 (P1)**: Starts after Phase 2; no dependency on US2-US4
- **User Story 2 (P1)**: Starts after Phase 2; no dependency on US1, but shares the API test-host foundation
- **User Story 3 (P1)**: Depends on US1 and US2 test suites plus existing project references
- **User Story 4 (P1)**: Depends on template test projects and coverage conventions; can proceed in parallel with US3

### Within Each User Story

- For executable template behavior, tests are written before implementation fixes and should fail before the required behavior is established; US4 skill guidance is validated by manual review
- Application models/services precede API integration where shared contracts are involved
- Story-specific implementation completes before moving to the next checkpoint
- User Story 3 validates aggregate coverage rather than a separate threshold per test project

---

## Parallel Opportunities

- Phase 1 test-project project files (T002-T004) can be created in parallel
- Foundational test conventions (T010-T012) can be created in parallel
- US1 application test classes (T015-T021) and security test classes (T022-T023) can be added in parallel
- US2 endpoint test classes (T025-T030) can be added in parallel
- US3 coverage collection for separate test projects (T036-T038) can run in parallel
- US4 skill edits can be divided by skill file; tasks editing the same file must be coordinated
- Polish tasks (T059-T063) can run in parallel where they touch separate files

## Parallel Example: User Story 1

```text
Task: "T015 Add UserQueryHandlerTests.cs in tests/Template.Application.Tests/Handlers/"
Task: "T016 Add UserCommandHandlerTests.cs in tests/Template.Application.Tests/Handlers/"
Task: "T022 Add PasswordHasherTests.cs in tests/Template.Security.Tests/"
Task: "T023 Add TokenServiceTests.cs in tests/Template.Security.Tests/"
```

## Parallel Example: User Story 2

```text
Task: "T025 Add ApiHandlerTests.cs in tests/Template.Api.Tests/Handlers/"
Task: "T026 Add AuthenticationMapperTests.cs in tests/Template.Api.Tests/Endpoints/"
Task: "T027 Add UserMapperTests.cs in tests/Template.Api.Tests/Endpoints/"
Task: "T028 Add StatusMapperTests.cs in tests/Template.Api.Tests/Endpoints/"
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1: Setup
2. Complete Phase 2: Foundational
3. Complete Phase 3: User Story 1
4. Stop and validate application/security tests independently
5. Deploy or continue only after the MVP behavior is passing

### Incremental Delivery

1. Complete Setup and Foundational phases
2. Add and validate User Story 1: application/security behavior
3. Add and validate User Story 2: API behavior
4. Add and validate User Story 3: build and combined coverage
5. Add and validate User Story 4: generated-solution parity
6. Finish with polish and final evidence

### Parallel Team Strategy

- Developer A: User Story 1 application/security tests
- Developer B: User Story 2 API test host and route tests
- Developer C: User Story 3 coverage/build validation
- Developer D: User Story 4 skill updates and manual guidance review
