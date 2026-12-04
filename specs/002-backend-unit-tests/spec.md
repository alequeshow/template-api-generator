# Feature Specification: Backend Unit Tests

**Feature Branch**: `not created`

**Created**: 2026-12-01

**Status**: Draft

**Input**: User description: "I want to introduce unit tests to all backend (.net) projects that are applicable to unit test: Api, Application, Security. The unit tests should use xUnit as test framework and dependencies should be replaced by Moq (Mock<>) implementations. Each application project should have a respective test project and all testing projects should be under ./tests folders (sibling of ./src). Frontend test is out of scope. No changes should be made in the production code to fit any test. A minimum of 80% coverage should be implemented in this spec. Make sure the application is still compilable."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Verify Application and Security Behavior (Priority: P1)

As a maintainer, I want isolated tests for application and security behavior so that regressions in business workflows, credential handling, and token behavior are found before changes are delivered.

**Why this priority**: Application and security behavior are core backend responsibilities, and regressions can affect both user workflows and protection of accounts.

**Independent Test**: Run the application and security test projects independently and confirm their behavior assertions pass without requiring live external services.

**Acceptance Scenarios**:

1. **Given** a supported application workflow and its dependencies, **When** its unit tests run with dependencies mocked, **Then** the expected result and relevant failure behavior are verified.
2. **Given** password-hashing or token behavior, **When** its unit tests run, **Then** the expected security contract and relevant invalid-input or failure behavior are verified.

---

### User Story 2 - Verify API Behavior (Priority: P1)

As a maintainer, I want unit tests for the backend API project's testable behavior so that request handling and response mapping regressions are detected without relying on a deployed service.

**Why this priority**: The API is the backend's public entry point and needs focused verification alongside its application and security dependencies.

**Independent Test**: Run the API test project independently and verify representative successful and unsuccessful request-handling outcomes without starting external infrastructure.

**Acceptance Scenarios**:

1. **Given** a supported API request and controlled collaborators, **When** the corresponding unit test runs, **Then** the expected handling and response outcome are verified.
2. **Given** invalid input or a collaborator failure, **When** the corresponding unit test runs, **Then** the API's existing error behavior is verified.

---

### User Story 3 - Maintain a Reliable Test Suite (Priority: P1)

As a maintainer, I want the backend test projects to run as part of the solution and achieve the agreed coverage target so that the added confidence does not come at the cost of a broken build.

**Why this priority**: The tests are useful only if contributors can run them consistently and the application remains buildable.

**Independent Test**: Build the template solution, run all three backend test projects, and inspect its combined coverage result for the in-scope production projects.

**Acceptance Scenarios**:

1. **Given** the template solution and its three backend test projects, **When** the solution is built, **Then** the build succeeds.
2. **Given** all three in-scope template test projects have completed, **When** coverage is assessed across the in-scope production projects, **Then** the combined line coverage is at least 80%.
3. **Given** the frontend project, **When** this feature is implemented, **Then** no frontend test project or frontend test work is added as part of this feature.
4. **Given** the three backend test projects, **When** their setup and test dependencies are reviewed, **Then** they use xUnit and Moq `Mock<T>` instances for replaceable dependencies.

---

### User Story 4 - Preserve Testability in Generated Solutions (Priority: P1)

As a maintainer generating a new API from JSON schemas, I want the generated solution to include backend test projects and tests for schema-generated behavior so that generated code retains regression protection.

**Why this priority**: Without adapting generation, test improvements to the template would be lost in newly generated solutions, and schema-driven endpoints would remain untested.

**Independent Test**: Manually review the project-generation and schema-mapper skill instructions against the acceptance scenarios below; no generated solution is required for this feature validation.

**Acceptance Scenarios**:

1. **Given** the project-generation skill, **When** its instructions are reviewed, **Then** they require API, Application, and Security test projects under generated root `tests/`, adapted to the solution name and included in the solution.
2. **Given** any number of schema entities, **When** the schema-mapper instructions are reviewed, **Then** they require corresponding tests for every entity's query and command handlers, API routes, and other generated behavior-bearing classes, with representative success and failure assertions and controlled dependencies.
3. **Given** the `--no-frontend` option, **When** the skill instructions are reviewed, **Then** they require all three backend test projects and per-entity backend tests without frontend test assets.

### Edge Cases

- When a behavior requires a database, network call, or other external collaborator, tests isolate that dependency rather than requiring a live service.
- When a production behavior is not testable without changing production code solely for testability, the test work must not introduce that production-code change; any resulting coverage limitation must be reported rather than hidden.
- When a project has no dependency to replace, tests exercise the production behavior directly and do not create unnecessary mocks.
- When a test project fails to build or run, the combined coverage result does not count as satisfying the threshold.
- When a change affects only frontend code, it remains outside this feature's test scope.
- When coverage is collected for a generated solution, schema-generated production lines in its in-scope assemblies remain in the denominator; only compiler-generated and build-output files are excluded.
- When a generated solution omits the frontend, backend test project generation requirements remain unchanged.
- When a schema-generated type is only a data container with no behavior, tests do not assert trivial property access solely to increase coverage.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The feature MUST add unit-test coverage for the template backend projects `Template.Api`, `Template.Application`, and `Template.Security`, and preserve corresponding behavior tests when those projects are generated under a solution-specific namespace.
- **FR-002**: Each in-scope backend project MUST have its own corresponding test project under a root-level `tests/` directory, sibling to `src/`. Generated test-project names MUST follow `{SolutionName}.Api.Tests`, `{SolutionName}.Application.Tests`, and `{SolutionName}.Security.Tests`.
- **FR-003**: The test projects MUST use xUnit as their test framework.
- **FR-004**: Tests MUST isolate replaceable dependencies with Moq `Mock<T>` instances where those dependencies need to be controlled; API route tests MUST use an in-process test host. Test execution MUST NOT require live databases, network services, or other external infrastructure for unit-test cases.
- **FR-005**: The API test project MUST verify representative existing request-handling and response behavior, including relevant success and failure cases, and MUST receive tests for schema-generated entity routes.
- **FR-006**: The application test project MUST verify representative existing use-case and service behavior, including relevant success and failure cases, and MUST receive tests for schema-generated entity query and command handlers.
- **FR-007**: The security test project MUST verify representative existing password-hashing and token-service behavior, including relevant valid and invalid cases.
- **FR-008**: Combined line coverage for production code in the template API, Application, and Security projects MUST be at least 80%. Coverage MUST be calculated across those three production projects together, not as a separate threshold per project. Test code, frontend code, compiler-generated code, and build-output files are excluded. If coverage is collected for a generated solution, schema-generated production source within an in-scope assembly MUST remain in the denominator; no generated-solution coverage threshold is required.
- **FR-009**: This feature MUST NOT modify existing production code solely to enable tests. The project-generation and schema-mapper guidance may add test assets but MUST preserve generated production behavior.
- **FR-010**: Frontend testing MUST remain out of scope; this feature MUST NOT add frontend test projects or frontend tests.
- **FR-011**: The template .NET solution and generated .NET solutions, including their added test projects, MUST remain compilable.
- **FR-012**: The project-generation skill MUST create the three corresponding backend test projects under generated root `tests/`, add them to the generated solution, and do so whether or not `--no-frontend` is selected.
- **FR-013**: The schema-mapper skill MUST generate tests for every schema entity's application query/command handlers, API routes, and other generated behavior-bearing classes in the corresponding generated test projects. Tests MUST exercise behavior-bearing paths using real handlers and mocked replaceable dependencies; they MUST NOT add frontend tests or trivial tests solely for data-container properties.
- **FR-014**: Generated test project namespaces, project references, solution entries, and coverage filters MUST be adapted to the requested solution name.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: The template contains three distinct test projects corresponding to its API, Application, and Security projects, under root `tests/` and included in the solution; manual review confirms the project-generation skill requires their adapted counterparts in generated solutions.
- **SC-002**: Combined line coverage across the three in-scope template production projects is at least 80%, with test/frontend/compiler-generated/build-output code excluded.
- **SC-003**: The template solution builds successfully with all three backend test projects included; generated-solution compilation remains an intended requirement but is not verified by US4's manual review.
- **SC-004**: No frontend test projects or frontend tests are introduced by this feature.
- **SC-005**: Unit-test cases for the in-scope projects can run without access to live external services.
- **SC-006**: Manual review confirms that the skills require tests for every schema entity's handlers, routes, and other behavior-bearing generated classes, and retain backend tests with `--no-frontend` without creating frontend test assets.

## Assumptions

- The three projects explicitly named by the user are the complete in-scope set; other backend libraries are not included.
- "Combined coverage" means the aggregate percentage of executable production lines covered across the three in-scope projects, rather than a separate 80% minimum for each project.
- Each test project reports its own results, while the 80% acceptance threshold is assessed over the combined in-scope production-code denominator.
- The test suite verifies existing production behavior and adapts to current contracts; it does not require production changes to create test seams.
- The build compatibility requirement applies to the .NET solution after test projects are added.
- Generated solutions always include the three backend test projects, including when frontend generation is disabled.
- Schema-specific behavior tests are added to the generated Application and API test projects; the Security test project is copied/adapted from the template because schema entities do not add security behavior.
- The 80% combined target applies to the template only. If generated coverage is collected, schema-generated C# source in the API or Application assemblies counts toward the denominator; model/contract files and other backend assemblies are outside the three-project coverage scope.
- Manual skill review establishes that generation instructions specify the required assets; it does not demonstrate that generated solutions build or their tests pass.
