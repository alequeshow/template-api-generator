# Tasks: Backend Agent Foundation

**Input**: Design documents from `/specs/008-agent-foundation/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/agent-contract.md, quickstart.md

**Tests**: Generate focused tests for the acceptance scenarios in spec.md; tests are written before implementation for each story.

**Organization**: Tasks are grouped by user story to keep each increment independently implementable and testable.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (US1, US2, US3)
- Include exact file paths in descriptions

## Path Conventions

- Backend project: `src/`
- Tests: `tests/`
- Solution: `ApiGenerator.sln`

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Establish the agent foundation project and approved package-isolation boundary.

- [X] T001 Create the `Template.Ai` SDK project in `src/Template.Ai/Template.Ai.csproj` targeting `net10.0`.
- [X] T002 Add `src/Template.Ai/Template.Ai.csproj` to `ApiGenerator.sln`.
- [X] T003 [P] Create the initial `Template.Ai` directories `src/Template.Ai/Interfaces`, `src/Template.Ai/Configuration`, `src/Template.Ai/Factories`, `src/Template.Ai/Providers/GitHubCopilot`, and `src/Template.Ai/Extensions`.
- [X] T004 [P] Create the `Template.Ai.Tests` xUnit project in `tests/Template.Ai.Tests/Template.Ai.Tests.csproj` targeting `net10.0`.
- [X] T005 Add `tests/Template.Ai.Tests/Template.Ai.Tests.csproj` to `ApiGenerator.sln`.

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Record the approved Copilot SDK usage boundary and establish shared provider-independent types before any user-story implementation.

**CRITICAL**: The Copilot SDK may be used only inside `Template.Ai`; consuming projects must not receive SDK compile assets or public SDK types, but required runtime assets must remain available.

- [X] T006 Record in `specs/008-agent-foundation/research.md` the user's approval to use the required Copilot SDK client inside `Template.Ai`, with downstream compile assets and public SDK types prohibited.
- [X] T007 Record package versions, authentication/runtime prerequisites, account-catalog model resolution, native `Auto` mapping, and `FusionTier` support in `specs/008-agent-foundation/research.md`.
- [X] T008 Define `AgentProvider` and `AgentModel` enums in `src/Template.Model/Agent/AgentProvider.cs` and `src/Template.Model/Agent/AgentModel.cs`; include `Auto`, `MaiCode2`, `ClaudeSonnet56`, `GeminiHelium`, and `Gpt61Terra`, resolving each named value to an exact catalog ID at agent creation.
- [X] T009 Define `AgentOptions` in `src/Template.Ai/Configuration/AgentOptions.cs` with `Enabled`, `Provider`, `Model`, and optional provider-neutral `AgentFusionTier`; include no credential fields or runtime path setting.
- [X] T010 Define `IAgent<TData, TResult>` in `src/Template.Ai/Interfaces/IAgent.cs` with reference-type constraints on both parameters and `Task<TResult> RunAsync(TData data, CancellationToken cancellationToken)`.
- [X] T011 Add the project reference from `src/Template.Ai/Template.Ai.csproj` to `src/Template.Model/Template.Model.csproj`.
- [X] T012 Add `Microsoft.Agents.AI.GitHub.Copilot` 1.28.0 and `GitHub.Copilot.SDK` 1.0.34 to `src/Template.Ai/Template.Ai.csproj`; keep compile assets private to `Template.Ai` while preserving required runtime assets.
- [X] T013 [P] Add test project references from `tests/Template.Ai.Tests/Template.Ai.Tests.csproj` to `src/Template.Ai/Template.Ai.csproj` and `src/Template.Model/Template.Model.csproj`.

**Checkpoint**: Foundation is ready only after the package exception is documented, the SDK dependency boundary is verified, and model enum values are either mapped to verified IDs or explicitly unsupported.

---

## Phase 3: User Story 1 - Run an agent through a common contract (Priority: P1) MVP

**Goal**: Create and execute a typed agent through `IAgent<TData, TResult>` while isolating all provider-specific types.

**Independent Test**: Configure one verified GitHub Copilot model and authenticated runtime, execute a reference-type request, verify the typed result returns through `IAgent<TData, TResult>`, and confirm cancellation is not converted into success.

### Tests for User Story 1

- [X] T014 [P] [US1] Add contract tests for reference-type constraints and `RunAsync` behavior in `tests/Template.Ai.Tests/Interfaces/AgentContractTests.cs` and `tests/Template.Ai.Tests/Factories/AgentFactoryTests.cs`.
- [X] T015 [P] [US1] Add pre-dispatch and in-progress cancellation tests in `tests/Template.Ai.Tests/Factories/AgentFactoryTests.cs`.
- [X] T016 [P] [US1] Add a representative GitHub Copilot reference-type live or conditional integration test in `tests/Template.Ai.Tests/Integration/GitHubCopilotAgentIntegrationTests.cs`.

### Implementation for User Story 1

- [X] T017 [P] [US1] Implement the provider adapter in `src/Template.Ai/Providers/GitHubCopilot/GitHubCopilotBackend.cs` and `GitHubCopilotAgent.cs` with no tools, MCP servers, shell, file, or URL capabilities.
- [X] T018 [US1] Implement generic typed request/result adaptation in `src/Template.Ai/Providers/GitHubCopilot/GitHubCopilotAgent.cs` without exposing provider SDK types or universal conversion.
- [X] T019 [US1] Implement asynchronous `AgentFactory.CreateAsync<TData, TResult>` in `src/Template.Ai/Factories/AgentFactory.cs` using provider-independent inputs and return types plus caller-owned input/result conversion delegates.
- [X] T020 [US1] Register `AgentFactory` and the GitHub Copilot adapter in `src/Template.Ai/Extensions/ServiceCollectionExtensions.cs` through dependency injection.
- [X] T021 [US1] Integrate conditional agent service registration with `src/Template.Api/Extensions/ServiceCollectionExtensions.cs` without changing existing application workflows or public API contracts.
- [X] T022 [US1] Propagate pre-dispatch cancellation and execution cancellation in `src/Template.Ai/Providers/GitHubCopilot/GitHubCopilotAgent.cs`, returning cancellation outcomes rather than successful results.

**Checkpoint**: User Story 1 is complete when a representative typed request succeeds through the common contract and all cancellation tests pass.

---

## Phase 4: User Story 2 - Select and validate an agent configuration (Priority: P2)

**Goal**: Select only supported provider/model combinations and fail clearly for invalid or unavailable configuration.

**Independent Test**: Create each documented supported combination, reject unknown provider/model values and mismatches, validate missing enabled settings at startup, and confirm disabled integration leaves existing workflows operational.

### Tests for User Story 2

- [X] T023 [P] [US2] Add factory selection tests for supported, unsupported, unknown, and mismatched provider/model combinations, including `Auto` translation and unresolved catalog names, in `tests/Template.Ai.Tests/Factories/AgentModelResolverTests.cs` and `AgentFactoryTests.cs`.
- [X] T024 [P] [US2] Add options validation and registration tests for missing required settings and disabled/absent integration in `tests/Template.Ai.Tests/Configuration/AgentServiceCollectionExtensionsTests.cs`.

### Implementation for User Story 2

- [X] T026 [US2] Implement options binding and startup validation in `src/Template.Ai/Configuration/AgentOptions.cs` and `src/Template.Ai/Extensions/ServiceCollectionExtensions.cs`; use the consistent `Agent:GitHubCopilot` section.
- [X] T027 [US2] Implement exact enum and provider/model compatibility checks in `src/Template.Ai/Factories/AgentFactory.cs`, translating `Auto` to the provider-native selector and resolving other enum values to exact account-catalog IDs without fallback.
- [X] T028 [US2] Implement safe missing-credential, authentication, unavailable-model, and provider-failure reporting in `src/Template.Ai/Providers/GitHubCopilot/GitHubCopilotAgent.cs`.
- [X] T029 [US2] Apply conditional startup registration in `src/Template.Api/Extensions/ServiceCollectionExtensions.cs` so absent or disabled configuration preserves existing behavior.

**Checkpoint**: User Story 2 is complete when every supported combination is creatable, every representative invalid combination is rejected, and disabled configuration remains safe.

---

## Phase 5: User Story 3 - Prepare safely for future features (Priority: P3)

**Goal**: Keep the foundation narrowly scoped, non-persistent, provider-isolated, and free of privileged actions or sensitive diagnostics.

**Independent Test**: Inspect registrations and execution configuration to confirm no tools or privileged actions are enabled, no persistence or endpoint is introduced, and logs/errors expose no credentials or sensitive content.

### Tests for User Story 3

- [X] T030 [P] [US3] Add security and scope tests proving no tools, MCP servers, or file/config discovery are enabled in `tests/Template.Ai.Tests/Security/SecurityScopeTests.cs`; verify no persistence or endpoint changes in the final scope check.
- [X] T031 [P] [US3] Add diagnostic tests proving credentials and sensitive request/result content are absent from errors and logs in `tests/Template.Ai.Tests/Diagnostics/DiagnosticSanitizationTests.cs`.

### Implementation for User Story 3

- [X] T032 [US3] Finalize provider isolation in `src/Template.Ai/Providers/GitHubCopilot/` and verify public contracts in `src/Template.Ai/Interfaces/IAgent.cs`.
- [X] T033 [US3] Implement structured, sanitized diagnostics in `src/Template.Ai/Factories/AgentFactory.cs` and `Providers/GitHubCopilot/` without credential, request, or result values.
- [X] T034 [US3] Document feature-specific conversion ownership and explicit out-of-scope universal conversion in XML documentation on `src/Template.Ai/Interfaces/IAgent.cs` and `Factories/AgentFactory.cs`.
- [X] T035 [US3] Verify that no database migration, frontend route, agent storage, or external application endpoint is introduced under `src/Template.Api/`, `src/Template.Application/`, `src/Template.DatabaseFactory/`, or `src/Template.Model/`.

**Checkpoint**: All user stories are complete only when the security and scope checks pass and provider SDK types remain absent from public agent contracts.

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Complete repository validation and update feature evidence.

- [X] T036 [P] Update `specs/008-agent-foundation/quickstart.md` with the final resolved package, authentication, runtime, model, and validation commands.
- [X] T037 [P] Format and review all C# files added by this feature for repository conventions; the changed API call sites and new C# files pass targeted whitespace verification.
- [X] T038 Run `dotnet build ApiGenerator.sln` and resolve build failures introduced by the agent foundation (pass: 0 warnings, 0 errors on final build).
- [X] T039 Run `dotnet test ApiGenerator.sln --no-build` and record pass/fail outcomes, including provider tests that cannot run because credentials or account model access are unavailable (pass: 114 passed, 0 failed, 2 conditional provider tests skipped).
- [X] T040 Run repository-wide searches for provider SDK types in `src/Template.Ai/Interfaces/`, credentials or sensitive content in agent diagnostics, and agent persistence or endpoint registrations.
- [X] T041 Review `specs/008-agent-foundation/plan.md`, `specs/008-agent-foundation/spec.md`, and `specs/008-agent-foundation/tasks.md` together and confirm the approved SDK boundary, model candidates, `Auto` mapping, and Fusion routing decisions are consistent.

**Validation evidence**: `dotnet build ApiGenerator.sln -v:minimal` passed with 0 warnings and 0 errors; `dotnet test ApiGenerator.sln --no-build -clp:ErrorsOnly` passed with 114 passed, 0 failed, and 2 conditional provider tests skipped. A downstream compile probe failed as expected with `CS0246` for `GitHub.Copilot`; restore assets show SDK/framework compile placeholders but runtime DLLs in both the test and API consumers. An explicit catalog-only attempt failed before returning entries: the configured runtime override failed protocol verification, and the package-bundled runtime failed during RPC. Therefore account-specific candidate availability and live agent execution remain unverified.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; can start immediately.
- **Foundational (Phase 2)**: Depends on Setup completion and blocks every user story.
- **SDK boundary (T006, T012)**: The user-approved package exception is documented; provider implementation depends on the compile/runtime asset boundary being verified.
- **User Story 1 (Phase 3)**: Depends on the complete foundational phase, especially T006-T013.
- **User Story 2 (Phase 4)**: Depends on foundational completion; may proceed after or in parallel with US1.
- **User Story 3 (Phase 5)**: Depends on foundational completion; security validation can proceed in parallel with user-story implementation.
- **Polish (Phase 6)**: Depends on all desired user stories completing.

### User Story Dependencies

- **User Story 1 (P1)**: Independent after the FR-007 resolution and foundational types exist.
- **User Story 2 (P2)**: Shares factory/options infrastructure with US1 but remains testable independently.
- **User Story 3 (P3)**: Cross-cutting security review; depends on US1/US2 implementation but can begin its static checks earlier.

### Within Each User Story

- Tests are written first and must fail before implementation.
- Data/enums and options precede factories.
- Factory and provider adapter precede host registration.
- Core implementation precedes diagnostics and scope validation.

---

## Parallel Opportunities

- T003-T005 can run in parallel after T001-T002 establish the solution structure.
- T008-T010 and T013 can run in parallel once package resolution and project references are established.
- US1 tests T014-T016 can run in parallel.
- US1 models/adapter tasks T017-T018 can run in parallel across separate files before factory and registration tasks complete.
- US2 tests T023-T024 and US3 tests T030-T031 can run in parallel.
- Different user stories can proceed in parallel only after the SDK boundary and Phase 2 foundation are complete.

---

## Parallel Example: User Story 1

```text
Task: "T014 Add contract tests for reference-type constraints and RunAsync behavior"
Task: "T015 Add pre-dispatch and in-progress cancellation tests"
Task: "T016 Add the representative GitHub Copilot integration test"
Task: "T017 Implement the provider adapter"
```

---

## Parallel Example: User Story 2

```text
Task: "T023 Add supported and unsupported factory selection tests"
Task: "T024 Add options validation and disabled/absent integration tests"
```

---

## Parallel Example: User Story 3

```text
Task: "T030 Add security and scope tests"
Task: "T031 Add diagnostic sanitization tests"
Task: "T035 Verify no persistence, endpoint, frontend, or migration changes"
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1: Setup.
2. Complete Phase 2: Foundational and verify the approved SDK compile/runtime asset boundary.
3. Complete Phase 3: User Story 1.
4. Stop and validate a representative typed request, cancellation behavior, and provider isolation.
5. Deploy/demo only if the foundation is enabled and validated.

### Incremental Delivery

1. Complete Setup plus Foundational.
2. Add User Story 1 and validate it independently.
3. Add User Story 2 and validate selection/configuration behavior.
4. Add User Story 3 and validate security and scope.
5. Run the Polish phase and final solution checks.

### Parallel Team Strategy

1. Team completes Setup and the FR-007/Foundation gate together.
2. Developer A: User Story 1 contract and provider adapter.
3. Developer B: User Story 2 factory, options, and startup validation.
4. Developer C: User Story 3 security, diagnostics, and scope checks.
5. Integrate only after each story passes its independent checkpoint.

---

## Notes

- [P] tasks = different files, no dependencies
- [Story] labels map tasks to spec.md user stories
- T006 records the approved SDK boundary; T012 and consumer verification confirm compile-time isolation
- Each user story should be independently completable and testable
- Tests must fail before implementation when included
- Stop at every checkpoint to validate the story independently
- Avoid provider SDK types in public contracts, sensitive diagnostics, persistence, tools, or new endpoints
