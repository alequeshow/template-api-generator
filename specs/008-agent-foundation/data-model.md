# Data Model

## Agent

The foundation exposes a generic contract, not a persisted entity.

| Field | Type | Description |
|---|---|---|
| `RunAsync` | Operation | Accepts typed input and `CancellationToken`; returns typed output asynchronously |

Type constraints: `TData` and `TResult` are reference types. Feature-specific types own their own conversion.

## AgentProvider

Enum in `Template.Model`:

| Value | Meaning |
|---|---|
| `Unspecified` | Unconfigured sentinel; invalid when enabled |
| `GitHubCopilot` | The sole supported provider |

Unknown numeric or string provider values are invalid and must be rejected.

## AgentModel

Enum in `Template.Model`:

| Value | SDK identifier | Status |
|---|---|---|
| `Unspecified` | N/A | Unconfigured sentinel; invalid when enabled |
| `Auto` | `auto` | Explicit enum value; provider adapter maps to native automatic selection |
| `MaiCode2` | Resolved from account catalog | Candidate; resolve exact ID per authenticated account |
| `ClaudeSonnet56` | Resolved from account catalog | Candidate; resolve exact ID per authenticated account |
| `GeminiHelium` | Resolved from account catalog | Candidate; resolve exact ID per authenticated account |
| `Gpt61Terra` | Resolved from account catalog | Candidate; resolve exact ID per authenticated account |

Named candidates are supported for an agent instance only if `CopilotClient.ListModelsAsync()` returns one
unambiguous matching catalog entry for the authenticated account. The implementation uses the returned ID
verbatim; it does not guess IDs from labels or hardcode account-specific IDs. Unknown enum values and unresolved
candidates are rejected without fallback. Catalog IDs are not exposed through public contracts.

## AgentOptions

The current abstract shared type is bound through provider-specific types and is not persisted.

| Field | Type | Validation |
|---|---|---|
| `Enabled` | `bool` | Default false |
| `Provider` | `AgentProvider` | Abstract, read-only provider identity supplied by the concrete options type |
| `Model` | `AgentModel` | Required and one of the enum values when enabled |

`GitHubCopilotAgentOptions` fixes `Provider` to `GitHubCopilot` and uses `Agents:GitHubCopilot`. The current
base type also exposes a Copilot-specific section constant; provider registration uses the concrete type's
constant. A new provider should define its own options and section without modifying shared option fields.

### Copilot authentication

| Field | Type | Validation |
|---|---|---|
| `AuthorizationToken` | Provider-specific secret string | Required, nonblank and not a placeholder when Copilot is enabled; external configuration only |

The option binds from external configuration and the backend forwards it to the pinned SDK's
`CopilotClientOptions.GitHubToken`. API appsettings contain an empty value, never a usable credential. Runtime
authentication remains account-dependent and has not been verified here. No secret values appear in validation
messages, exceptions, or diagnostics.

### Fallback configuration

| Key | Type | Validation |
|---|---|---|
| `Agents:Fallback:Enabled` | `bool` | Defaults to false |
| `Agents:Fallback:Providers` | Ordered provider names | Reject duplicates and unknown names; only enabled registered alternatives are attempted |

The implemented factory requires the requested provider to be enabled and registered and does not retry it as an
alternative. Each eligible alternative uses its own bound model and credentials. Fallback is limited to
positively identified quota/credit or entitlement restrictions during creation or before dispatch; ambiguous
failures fail closed. An ineligible failure from an attempted alternative stops the chain. Never retry a
dispatched run. Copilot SDK failures are not currently classified as eligible because a reliable signal has not
been established.

## Factory Request

`AgentFactory.CreateAsync(options, inputFormatter, resultParser, cancellationToken)` is a provider-independent
creation operation. `AgentOptions` carries the requested provider and model. `inputFormatter` and
`resultParser` are feature-specific conversion functions; no universal object conversion is introduced.
The factory:

1. Rejects unknown providers and enum values; the current implementation directly uses the Copilot backend.
2. Rejects provider/model mismatches.
3. Rejects missing enabled configuration.
4. Applies the configured opt-in fallback policy only to eligible pre-dispatch provider failures.
5. Translates `Auto` directly to the provider-native `"auto"` selector; it does not require a catalog row.
6. Resolves named model enum values to exact account-catalog IDs; unavailable or ambiguous values fail without
   fallback.

## Relationships

- `AgentFactory` consumes `AgentProvider`, `AgentModel`, and `AgentOptions`.
- `IAgent<TData, TResult>` is returned without exposing `AIAgent`, `CopilotClient`, or SDK result types.
- `GitHubCopilotAgent<TData,TResult>` adapts provider results for one feature-specific request/result pair and
  uses caller-provided conversion functions without exposing provider SDK types.
- No entity or repository is added.
