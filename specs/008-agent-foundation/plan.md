# Implementation Plan: Backend Agent Foundation

**Branch**: `feature/spec-008-ai-agent-foundation` | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/008-agent-foundation/spec.md`

## Summary

Add a provider-independent `Template.Ai` foundation and a GitHub Copilot-backed implementation behind
`IAgent<TData, TResult>`, while keeping agent execution outside application workflows and public API contracts.
The user approved using the Copilot SDK client required by the Microsoft Agent Framework integration, provided
its compile-time visibility and public types remain isolated to `Template.Ai`. The provider implementation maps
the public `AgentModel.Auto` enum value to an `auto` entry in the authenticated account catalog. Named models
are mapped only to exact IDs confirmed through that catalog. The current options hierarchy and independent
registration are in place, but the factory is tied to Copilot. Follow-up work adds external token configuration,
provider routing, and the narrowly scoped opt-in fallback described below.

## Technical Context

**Language/Version**: C# on .NET 10

**Primary Dependencies**: `Microsoft.Agents.AI.GitHub.Copilot` 1.28.0 and `GitHub.Copilot.SDK` 1.0.34,
used privately by `Template.Ai`; existing Microsoft Extensions configuration and dependency injection. Runtime
assets must remain available to consuming applications, while SDK compile assets and types must not be exposed.

**Storage**: N/A. No agent data, session persistence, or database schema.

**Testing**: Existing xUnit-based test projects plus focused integration checks against a configured
authenticated Copilot runtime. Live provider tests require local credentials and account model access.

**Target Platform**: ASP.NET Core .NET 10 backend in the existing API solution, Linux or Windows development
where a compatible Copilot runtime is available.

**Project Type**: Backend class library foundation plus existing ASP.NET Core host.

**Performance Goals**: No throughput target is specified. Agent runs are asynchronous and cancellation-aware.

**Constraints**: Provider SDK use is confined to `Template.Ai`; no SDK types in public contracts or downstream
compile references; no tools or privileged actions; no secrets in source or diagnostics; no model fallback and
no provider fallback except the explicit pre-dispatch policy below; no public application endpoint, persistence,
or frontend change.

**Scale/Scope**: One provider, GitHub Copilot; a small initial enum of documented model identifiers; one
representative reference-type agent demonstration.

## Constitution Check

*GATE: Implementation may proceed under the approved package-isolation boundary.*

**Backend scope**: the active constitution is [backend.md](../../.specify/memory/constitutions/backend.md).

| Gate | Result | Evidence |
|---|---|---|
| I. Layered architecture and contracts | Pass for design | `Template.Ai` owns the provider-independent contract and provider adapter; application workflows remain unchanged. |
| II. Generator integrity | Pass with review | Template and generated solutions must opt in explicitly; no existing behavior changes. |
| III. Authentication and security | Pass for design | External options, startup validation, cancellation, safe diagnostics, no credential logging. |
| IV. External integration boundaries | Pass with verification | The client and provider-specific code remain inside `Template.Ai`; consuming projects use provider-independent contracts. Verify package asset filtering and startup options. |
| V. Evidence-based verification | Pass for planning | Research cites package, NuGet, SDK, runtime, and repository evidence; live verification remains pending. |

The user explicitly approved the integration's Copilot SDK dependency. The 1.28.0 NuGet package declares
`GitHub.Copilot.SDK` 1.0.14 as a dependency for `net10.0`; pin SDK 1.0.34 inside `Template.Ai` because it
includes the required catalog API. Earlier restore evidence showed compile assets remain in `Template.Ai` but do
not flow to `Template.Ai.Tests`, while runtime assets do flow. Named model IDs remain account-catalog-backed;
`Auto` is an explicit enum member resolved to the provider-native `auto` catalog entry.

## Current Baseline and Remaining Design

- `AgentOptions` is abstract and contains `Enabled`, `Provider`, and `Model`;
  `GitHubCopilotAgentOptions` fixes the provider and binds under `Agents:GitHubCopilot`.
  The base type also currently exposes a Copilot-specific section constant; provider registration uses the
  concrete type's constant. The factory directly depends on the Copilot backend, so independent registration
  alone does not provide routing between providers.
- The registered `AgentFactory` has only an internal constructor, while standard Microsoft dependency injection
  activates public constructors. Registration is asserted but successful DI resolution is not covered; repair
  and test factory activation in the follow-up work.
- Follow-up work introduces provider-specific registered handlers selected by provider, keeping the shared
  options structure unchanged when a new provider is added. Only Copilot is a real provider; tests use fakes.
  The requested provider must be registered and enabled before any fallback is considered.
- `Agents:GitHubCopilot:AuthorizationToken` is a provider-specific secret supplied externally through normal
  .NET configuration. Enabled Copilot requires a nonblank, non-placeholder value at startup. The future backend
  passes it as `CopilotClientOptions.GitHubToken`; runtime authentication remains a separate check. The future
  checked-in API settings contain only a disabled section, nonsecret model selection, and an empty token.
- `Agents:Fallback:Enabled` defaults to false. When enabled, `Agents:Fallback:Providers` is an ordered list of
  alternative provider names; reject duplicate or unknown entries, ignore disabled/unregistered alternatives,
  and never retry the requested provider. Each eligible alternative uses its own configured model. Only
  positively identified quota/credit or subscription/entitlement failures before dispatch qualify. Other
  failures, cancellation, and any post-dispatch failure do not. If the pinned SDK does not expose a reliable
  classification, fail closed. An ineligible failure from an alternative also stops fallback. No alternate
  provider is presently available.
- Fallback can change which provider receives a subsequent request. Enabling it is an explicit operator choice;
  document that data-sharing boundary. Never send input to an alternate provider after a dispatch has begun.
- Earlier feature validation is historical. The account catalog and live run were not successfully verified;
  rerun focused and conditional checks after the future implementation, reporting skipped live checks honestly.

### Post-Design Constitution Re-check

The design is compliant at the architectural and security boundaries, subject to package-asset and model-catalog
verification:

- **I. Layered Architecture**: Pass.
- **II. Generator Integrity**: Pass for planning; implementation will require explicit opt-in.
- **III. Authentication and Security**: Pass for design, with credentials external and diagnostics sanitized.
- **IV. External Integration Boundaries**: Pass if client construction, SDK compile assets, and provider types
  remain inside `Template.Ai` and runtime assets continue to resolve in consuming applications.
- **V. Evidence-Based Verification**: Pass for planning; live provider verification is pending.

## Project Structure

### Documentation (this feature)

```text
specs/008-agent-foundation/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
└── contracts/
    └── agent-contract.md
```

### Source Code (repository root)

```text
src/
├── Template.Ai/
│   ├── Template.Ai.csproj
│   ├── Interfaces/
│   │   └── IAgent.cs
│   ├── Configuration/
│   │   └── AgentOptions.cs
│   │   └── GitHubCopilotAgentOptions.cs
│   ├── Factories/
│   │   ├── AgentFactory.cs
│   │   └── AgentModelResolver.cs
│   ├── Providers/
│   │   └── GitHubCopilot/
│   │       ├── GitHubCopilotAgent.cs
│   │       ├── GitHubCopilotBackend.cs
│   │       └── IGitHubCopilotBackend.cs
│   └── Extensions/
│       └── ServiceCollectionExtensions.cs
├── Template.Model/
│   └── Agent/
│       ├── AgentProvider.cs
│       └── AgentModel.cs
└── Template.Api/
    └── Extensions/
        └── ServiceCollectionExtensions.cs

tests/
├── Template.Ai.Tests/
│   ├── Configuration/
│   ├── Diagnostics/
│   ├── Factories/
│   ├── Integration/
│   ├── Interfaces/
│   └── Security/
└── existing test projects remain unchanged
```

**Structure Decision**: Add a self-contained `Template.Ai` backend library for the provider-independent
contract, factory, configuration, and provider adapter. Add provider enums to `Template.Model`. Register
agent services only when integration is enabled; do not add application handlers or API endpoints.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|---|---|---|
| Copilot SDK compile visibility | The integration package requires SDK types to create the agent, but consuming projects must remain provider-independent | Private compile assets from consumers while retaining runtime assets needed by the adapter. |
