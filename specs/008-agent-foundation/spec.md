# Feature Specification: Backend Agent Foundation

**Feature Branch**: `main` (existing branch; no branch created)

**Created**: 2026-12-28

**Status**: Draft - package boundary approved; account model catalog verification pending

**Input**: Create a provider-independent backend agent foundation with a working GitHub Copilot integration, using the requested project, contract, factory, provider and model representations. The required Copilot SDK client may be used inside `Template.Ai`, but must not be exposed as a compile-time dependency or public type to consuming projects.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Run an agent through a common contract (Priority: P1)

As a backend developer, I want to create and run an agent through a provider-independent contract so future application features can use agent capabilities without depending on provider-specific types.

**Why this priority**: A working end-to-end agent is the foundation for subsequent application features.

**Independent Test**: With a supported provider and model, valid configuration, and an authenticated runtime, create an agent and execute a representative request using reference-type input and result objects. Verify that the result reaches the caller through the common contract without exposing provider-specific types.

**Acceptance Scenarios**:

1. **Given** a supported GitHub Copilot model and valid configuration, **When** a developer creates an agent and submits a representative request, **Then** the agent returns the result through the common contract.
2. **Given** an agent run in progress, **When** the caller requests cancellation, **Then** the cancellation is propagated to the execution and the caller receives a cancellation outcome rather than a successful result.
3. **Given** an already-cancelled request, **When** the caller starts an agent run, **Then** the run is cancelled without submitting a new provider request.

### User Story 2 - Select and validate an agent configuration (Priority: P2)

As a backend developer, I want to select a supported provider and model and receive clear failures for invalid configurations so that agent creation is predictable.

**Why this priority**: Explicit selection prevents incorrect or unsupported agent configurations from being used, while `Auto` lets the provider choose a model when supported.

**Independent Test**: Create agents for each documented supported provider-model combination and exercise unsupported values, incompatible combinations, and missing required configuration.

**Acceptance Scenarios**:

1. **Given** a documented supported provider-model combination and its required settings, **When** a developer requests an agent, **Then** the factory creates an agent for that combination.
2. **Given** an unsupported provider, unsupported model, or incompatible provider-model combination, **When** a developer requests an agent, **Then** creation fails clearly without silently selecting another provider or model.
3. **Given** agent integration is configured with missing or invalid required settings, **When** the application starts, **Then** configuration validation reports the problem without exposing secrets.
4. **Given** agent integration is not configured or enabled, **When** an existing application workflow starts and runs without using an agent, **Then** it continues to work as before.

### User Story 3 - Prepare safely for future features (Priority: P3)

As an application maintainer, I want a narrowly scoped, secure foundation with documented dependencies so future agent-based features can be added without introducing persistence or privileged actions now.

**Why this priority**: The foundation must be usable and maintainable without changing existing application behavior.

**Independent Test**: Inspect the supported configuration and execute a representative agent request while checking that no agent tools or privileged actions are available, no new agent data is persisted, and existing application behavior remains unchanged.

**Acceptance Scenarios**:

1. **Given** the foundation is enabled, **When** an agent runs, **Then** it has no enabled tools or privileged actions such as shell execution, file operations, URL fetching, or MCP servers.
2. **Given** a future feature needs its own input and result types, **When** its developer implements the common contract, **Then** the feature can supply its own conversions without requiring a universal conversion mechanism in this foundation.
3. **Given** agent operations succeed or fail, **When** their diagnostics are recorded or presented, **Then** credentials and sensitive request or result contents are not disclosed.

### Edge Cases

- Unknown enum values and known models paired with the wrong provider are rejected.
- An unavailable, unauthorized, or otherwise failing provider produces a clear failure without a fabricated result or silent fallback.
- Missing credentials or runtime prerequisites are reported safely; secrets are never included in the error.
- Cancellation before dispatch and during execution is distinguishable from a successful run.
- When a documented model is unavailable to the configured account, execution fails clearly rather than switching models.
- No agent-specific storage, schema migration, frontend behavior, or existing application API contract is added or changed.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The backend solution MUST include a project named `Template.Ai`.
- **FR-002**: `Template.Ai\Interfaces` MUST expose `IAgent<TData, TResult>`, with both type parameters constrained to reference types and an asynchronous `RunAsync` operation accepting `TData` and a cancellation token and returning `TResult`.
- **FR-003**: The contract MUST allow callers to create and run an agent without depending on provider-specific types.
- **FR-004**: An `AgentFactory` MUST create an agent using the requested provider, model, and required configuration; it MUST reject unsupported or incompatible selections without fallback.
- **FR-005**: `Template.Model` MUST contain enum representations of providers and models, including an explicit `Auto` model value. GitHub Copilot MUST be the only provider in this feature. The initial named model values MUST be mapped to exact model IDs returned by the authenticated Copilot model catalog before they are considered supported. `Auto` MUST be translated by the provider-specific implementation to that provider's native automatic-selection value when supported; otherwise it MUST fail without fallback.
- **FR-006**: The feature MUST provide a working GitHub Copilot-backed agent for at least one verified supported model and demonstrate a representative reference-type request and result. Feature-specific agents own any input and result conversion; universal conversion for arbitrary types is out of scope.
- **FR-007**: Provider integration MUST use the Microsoft Agent Framework GitHub Copilot integration. The required Copilot SDK client and types MAY be used inside `Template.Ai` only. Copilot SDK types MUST NOT appear in public `Template.Ai` contracts, and SDK compile-time assets MUST NOT flow to consuming projects. Required runtime assets MAY flow transitively so applications using `Template.Ai` can execute it. Custom raw provider implementations are prohibited.
- **FR-008**: Agent execution MUST propagate cancellation and surface provider, authentication, and model failures without reporting success or silently substituting another provider or model.
- **FR-009**: When agent integration is enabled, required configuration MUST be validated at application startup, read through the existing configuration and options approach, and supplied externally. An unconfigured or disabled integration MUST NOT prevent unrelated existing workflows from operating.
- **FR-010**: Agent execution MUST NOT enable tools or privileged actions, including shell commands, file operations, URL fetching, and MCP servers.
- **FR-011**: Credentials MUST NOT be included in source, specifications, logs, or error messages. Diagnostics MUST NOT disclose sensitive request or result contents.
- **FR-012**: The feature MUST NOT introduce agent data persistence, application-specific agent workflows, frontend changes, new external application endpoints, or changes to existing application contracts.
- **FR-013**: Planning MUST map the required framework classes, methods, extensions, authentication and runtime prerequisites, supported model IDs, `Auto` behavior, and package dependencies to authoritative sources. Account-specific models MUST be verified through the authenticated SDK catalog before selection; model display names MUST NOT be guessed into IDs.
- **FR-014**: Provider-specific integration MUST remain isolated within `Template.Ai`, use dependency injection for client registration, and preserve existing authentication and authorization behavior. If the SDK exposes compile assets transitively, project asset settings MUST keep them private from consumers without suppressing required runtime assets.

### Key Entities

- **Agent**: A reusable capability that accepts a typed request and produces a typed result through a provider-independent contract.
- **Provider**: The service selected to execute an agent; GitHub Copilot is the only provider in this feature.
- **Model**: A supported model associated with a provider and selected when creating an agent.
- **Agent configuration**: The provider, model, and externally supplied settings required to create and run an agent; it is not persisted by this feature.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A representative request completes through the common contract for at least one verified supported GitHub Copilot model when valid access and configuration are available.
- **SC-002**: All documented supported provider-model combinations, including `Auto` when supported, can be selected; all representative unsupported or mismatched selections are rejected without fallback.
- **SC-003**: All representative pre-dispatch and in-progress cancellation checks produce cancellation rather than a successful result.
- **SC-004**: All representative missing-configuration, authentication, unavailable-model, and provider-failure checks produce clear failures without exposing credentials.
- **SC-005**: No agent-specific persistence, privileged tools, new application endpoints, or changes to existing public application contracts are introduced.
- **SC-006**: Maintainers can identify authoritative evidence for the integration prerequisites and exact model IDs, and can verify account availability through the SDK model catalog before implementation relies on a named model.

## Assumptions

- The calling developer has access to an authenticated GitHub Copilot runtime and a model available to that account; model availability may vary by account and deployment.
- Named model candidates to verify against the account catalog are MAI Code 2, Claude Sonnet 5.6, Gemini Helium, and GPT-6.1 Terra. Their display names alone do not establish supported SDK model IDs.
- `Auto` is a model-enum selection; Copilot Fusion is a separate `AgentFusionTier` routing preference associated with `Auto`, not a standalone model. SDK 1.0.34 exposes this evaluation-only routing setting.
- This foundation is not intended to deliver a user-facing agent feature or universal serialization of arbitrary objects.
- Existing application behavior remains available when the agent integration is disabled or not configured.
- The caller controls cancellation; no new timeout or retry policy is mandated by this specification.

## Dependencies and Feasibility

- The user has approved use of the Copilot SDK client required by the Microsoft Agent Framework GitHub Copilot integration, provided the implementation and compile-time dependency remain inside `Template.Ai`.
- Microsoft's [GitHub Copilot integration documentation](https://learn.microsoft.com/agent-framework/integrations/by-component/agent-services/github-copilot) constructs a Copilot SDK client before applying the Agent Framework extension. `Template.Ai` pins `Microsoft.Agents.AI.GitHub.Copilot` 1.28.0 and `GitHub.Copilot.SDK` 1.0.34.
- Restore verification confirms SDK compile assets stay within `Template.Ai` while runtime assets flow to consumers. Public agent contracts do not expose SDK types.
- The provider resolves named model enums to exact IDs from `CopilotClient.ListModelsAsync()` at creation time. No account-specific ID is hardcoded or claimed verified until observed in that account's catalog.
- The Copilot SDK model catalog is account-specific. The integration MUST map only exact catalog IDs; no model fallback is permitted. If a candidate display name is not present or is ambiguous, it remains unsupported.
