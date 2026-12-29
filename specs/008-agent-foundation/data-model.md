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

Copilot Fusion is an optional routing preference associated with `Auto`, not an `AgentModel` value. Represent
the supported `Standard`, `High`, and `Max` choices with a `Template.Ai`-owned enum and translate them to the
SDK's `CapiSessionOptions.FusionTier` inside the provider adapter.

## AgentOptions

Options are bound externally and not persisted.

| Field | Type | Validation |
|---|---|---|
| `Enabled` | `bool` | Default false |
| `Provider` | `AgentProvider` | Required and exactly `GitHubCopilot` when enabled |
| `Model` | `AgentModel` | Required and one of the enum values when enabled |
| `FusionTier` | Optional `AgentFusionTier` | Accepted only for `Auto`; mapped to SDK type privately |

Credentials are supplied outside the options object or through standard SDK authentication mechanisms.
No secret fields are included in validation messages or diagnostics.

## Factory Request

`AgentFactory.CreateAsync(options, inputFormatter, resultParser, cancellationToken)` is a provider-independent
creation operation. `AgentOptions` carries the requested provider and model. `inputFormatter` and
`resultParser` are feature-specific conversion functions; no universal object conversion is introduced.
The factory:

1. Rejects unknown providers and enum values.
2. Rejects provider/model mismatches.
3. Rejects missing enabled configuration.
4. Returns no fallback agent.
5. Translates `Auto` to the provider-native automatic selector and rejects it if unsupported.
6. Resolves named model enum values to exact account-catalog IDs; unavailable or ambiguous values fail without
   fallback.

## Relationships

- `AgentFactory` consumes `AgentProvider`, `AgentModel`, and `AgentOptions`.
- `IAgent<TData, TResult>` is returned without exposing `AIAgent`, `CopilotClient`, or SDK result types.
- `GitHubCopilotAgent<TData,TResult>` adapts provider results for one feature-specific request/result pair and
  uses caller-provided conversion functions without exposing provider SDK types.
- No entity or repository is added.
