# Phase 0 Research

## Decision: Approved Copilot SDK Usage with a Compile-Time Boundary

**Decision**: Use `Microsoft.Agents.AI.GitHub.Copilot` and its required `GitHub.Copilot.SDK` client inside
`Template.Ai`. The user approved this exception to the earlier provider-SDK prohibition, with the constraint
that consuming projects cannot compile against SDK types and public agent contracts do not expose them.

**Rationale**:

- The Microsoft Learn integration constructs `GitHub.Copilot.CopilotClient`, starts it, and calls
  `AsAIAgent`.
- The `Microsoft.Agents.AI.GitHub.Copilot` 1.28.0 NuGet metadata declares `GitHub.Copilot.SDK` 1.0.14 as a
  dependency for `net10.0`. `Template.Ai` explicitly pins the compatible `GitHub.Copilot.SDK` 1.0.34 package
  to use its model catalog; both packages are implementation details of `Template.Ai`.
- Package asset filtering must keep SDK compile assets private to `Template.Ai` while allowing runtime assets
  required to execute the adapter to flow to applications. An all-assets-private setting is not acceptable if it
  removes runtime dependencies.
- Restore verified that `Template.Ai.Tests` receives the Copilot SDK runtime DLL but a placeholder compile asset
  (`_._`); `Template.Ai` itself receives both SDK compile and runtime assets.
- A temporary compile probe in the consuming `Template.Ai.Tests` project failed with `CS0246` for the
  `GitHub` namespace, confirming SDK compile types are not available downstream. The probe was removed after
  the check.
- `Template.Api` restore assets likewise contain `_._` for both packages' compile groups and the SDK/framework
  DLLs under runtime groups.

**Alternatives considered**:

1. Use `Microsoft.Agents.AI.GitHub.Copilot` and hide `CopilotClient` behind the adapter. Chosen, with
   compile-time asset isolation and no SDK types in public signatures.
2. Require an Agent Framework-only client-construction API. Rejected because the documented .NET integration
   requires constructing the Copilot SDK client.
3. Build a custom raw provider implementation. Rejected because the Agent Framework extension is available.

**Authoritative sources**:

- Microsoft Learn, GitHub Copilot Agent Framework integration:
  https://learn.microsoft.com/agent-framework/integrations/by-component/agent-services/github-copilot
- NuGet, Microsoft.Agents.AI.GitHub.Copilot 1.28.0:
  https://www.nuget.org/packages/Microsoft.Agents.AI.GitHub.Copilot
- NuGet, GitHub.Copilot.SDK 1.0.34:
  https://www.nuget.org/packages/GitHub.Copilot.SDK/1.0.34
- NuGet, Microsoft.Agents.AI 1.29.0:
  https://www.nuget.org/packages/Microsoft.Agents.AI
- Microsoft Copilot SDK repository:
  https://github.com/microsoft/copilot-sdk
- Copilot SDK .NET README:
  https://raw.githubusercontent.com/microsoft/copilot-sdk/main/dotnet/README.md
- Copilot SDK getting-started guide:
  https://raw.githubusercontent.com/microsoft/copilot-sdk/main/docs/getting-started.md

## Decision: Runtime and Authentication Prerequisites

**Decision**: Validate required external configuration at startup; actual authentication, runtime, and model
availability are checked when the client is used.

- The Copilot SDK requires a GitHub Copilot subscription or approved BYOK configuration.
- The pinned SDK supports an explicit GitHub token. The enabled Copilot provider requires that token from
  external application configuration rather than depending on implicit SDK authentication.
- The .NET SDK package provides a matching native runtime; the default stdio connection starts it as a child
  process, so no separately running CLI is required.
- `CopilotClientMode.Empty` requires a `BaseDirectory` or `SessionFs`, and every session must explicitly
  supply `AvailableTools`. The adapter supplies an empty allowed-tool set and uses a unique temporary
  `BaseDirectory`, deleting it when the DI-owned client is disposed so session state is not retained.
- Because this temporary home does not reuse an existing `~/.copilot` login, the backend passes the configured
  token explicitly through `CopilotClientOptions.GitHubToken`. `GitHubCopilotAgentOptions` owns the
  provider-specific credential; `AgentOptions` remains credential-free. Live account authentication has not
  been verified.
- Startup validation verifies enabled integration settings without logging credentials. Authentication and the
  account model catalog are checked when the factory is asked to create an agent.
- Account/model availability is not guaranteed and must fail clearly for the selected model.

**Alternatives considered**:

- Allow an enabled provider to start without its required token. Rejected; missing credentials fail validation
  only when the provider is enabled. Disabled or absent integration does not block unrelated workflows.
- Cache model availability. Rejected because availability can vary by account and deployment.

## Decision: Enum Selection with Account-Catalog Verification

**Decision**: Keep `AgentModel` as an enum and include `Auto` as an explicit member. The Copilot provider adapter
maps `Auto` to the SDK's native `"auto"` selector. Map each other enum candidate to one exact catalog entry
returned for the authenticated account; do not infer provider IDs from labels or silently substitute another
model. If a candidate cannot be resolved uniquely, fail clearly and treat it as unsupported.

The user-provided account model candidates are:

| Candidate enum member | Account display label to verify | Support status |
|---|---|---|
| `Auto` | `auto` | Documented Copilot SDK selector; adapter maps directly to native `"auto"` |
| `MaiCode2` | MAI Code 2 | Must resolve to one exact authenticated catalog ID |
| `ClaudeSonnet56` | Claude Sonnet 5.6 | Must resolve to one exact authenticated catalog ID |
| `GeminiHelium` | Gemini Helium | Must resolve to one exact authenticated catalog ID |
| `Gpt61Terra` | GPT-6.1 Terra | Must resolve to one exact authenticated catalog ID |

The pinned `GitHub.Copilot.SDK` 1.0.34 package README documents selecting `"auto"` through
`session.Rpc.Model.SwitchToAsync("auto", AutoTier.Balance)` and supports selecting `auto` with
`SetModelAsync`. This verifies the SDK's native selector independently of concrete catalog rows, but does not
verify that a particular account or runtime can execute Auto.

`CopilotClient.ListModelsAsync()` returns the conversation model catalog for the authenticated account. The
resolved `GitHub.Copilot.SDK` 1.0.34 API includes `ListModelsAsync()`. Model
availability is account- and deployment-specific. The implementation resolves the requested enum to the
returned catalog ID at creation time and does not hardcode a candidate ID. A local catalog-only attempt did not
complete the runtime protocol handshake (`InvalidOperationException` with the configured runtime override and
`IOException` with the package-bundled runtime); no catalog entries were obtained. Account authentication and
candidate availability remain unverified and must not be claimed without a successful catalog check.

**Alternatives considered**:

- Hard-code guessed IDs from model display names. Rejected because the account catalog is authoritative and
  model IDs may differ from presentation labels.
- Use an unconstrained model string. Rejected because the approved contract preserves typed enum selection.

## Decision: Safe Execution Design

**Decision**: The provider adapter will use an empty tool set, no MCP server configuration, and no permission
handler that enables shell, file, or URL capabilities.

- The Copilot integration documentation states that shell/file/URL behavior is gated and not enabled by default.
- The implementation must additionally pass no tools and no MCP servers and must reject configuration that
  asks for them.
- The provider-specific permission or session configuration must be isolated in `Template.Ai`.

**Alternatives considered**:

- Enable built-in tools by default. Rejected by FR-010 and security risk.
- Implement a local allow/deny tool system. Rejected as out of scope.

## Decision: Cancellation and Failure Behavior

**Decision**: `RunAsync(TData, CancellationToken)` passes cancellation to the provider agent/session operation.
Pre-dispatch cancellation is checked before provider construction or message dispatch.

- Provider/authentication/model failures remain provider-visible but sanitized for callers.
- Never expose credentials, raw provider request content, provider response content, or environment details.
- Cancellation is returned as the standard cancellation outcome, distinguishable from an application result.

## Decision: Configuration and Dependency Injection

**Current state**: Bind `IOptions<GitHubCopilotAgentOptions>` under `Agents:GitHubCopilot`, conditional on
`Enabled`. The provider is fixed by the concrete options type; provider-specific backends are selected through
the factory without changing shared `AgentOptions`. Enabled Copilot requires these settings:

- `Enabled = true`
- `Model`
- `AuthorizationToken` from external .NET configuration; missing, blank, and placeholder values are invalid

The pinned package's `lib/net10.0/GitHub.Copilot.SDK.xml` documents
`CopilotClientOptions.GitHubToken`: an explicit token takes precedence and is passed to the runtime via an
environment variable. `UseLoggedInUser` defaults to false when that token is supplied. The backend passes the
configured token through this client option and retains the empty-mode and capability restrictions. Actual
account authentication still happens at runtime; its success has not been verified.

No credential values belong in `appsettings.json`, source, or validation messages. Use user secrets for local
development or external environment configuration, analogous to `MongoConfiguration:ConnectionString`.
API appsettings should contain only disabled-by-default nonsecret defaults and an empty token.

## Decision: Opt-in Pre-dispatch Provider Fallback

The requested provider must be registered and enabled. With `Agents:Fallback:Enabled` explicitly true, try
alternatives in `Agents:Fallback:Providers` order, skipping disabled or unregistered alternatives and using each
one's own configured model. Reject unknown or duplicate provider names and do not retry the requested provider.
Fallback applies only to positively identified quota/credit exhaustion or subscription/entitlement restrictions
encountered during creation or before dispatch. Invalid credentials/configuration, unsupported or unavailable
models, cancellation, and ambiguous errors never trigger fallback. After dispatch, no retry is permitted.
An ineligible failure from an attempted alternative stops the chain. Exhaustion returns a sanitized failure.
Opting in acknowledges that a subsequent request may go to another provider.

The local pinned SDK XML documents the token option and quota-related data types, but this review did not
establish a reliable error signal for classifying pre-dispatch failures. Verify documented, structured SDK
signals and their semantics before implementing a classifier; do not infer eligibility from arbitrary error
text or HTTP status alone. If reliable classification is unavailable, fail closed. Fake providers can test
policy behavior without claiming Copilot classification or a live second provider works.

The implementation now uses provider-local typed failure classifications only. Copilot catalog and execution
paths do not infer eligibility from exception text or HTTP status, so pre-dispatch fallback remains fail
closed until the pinned SDK exposes and documents a reliable structured signal. Fake-provider tests cover the
eligible quota/credit and subscription/entitlement policy branches without claiming live Copilot behavior.

## Resolved Decisions and Remaining Verification

| Unknown | Resolution |
|---|---|
| Framework types and extension | Agent Framework `AIAgent`, `AsAIAgent`, provider extension package, and SDK runtime; the user approved SDK client construction inside `Template.Ai`. |
| Runtime prerequisite | Matching native Copilot runtime; SDK can bundle or locate it; a subscription or approved auth is required. |
| Authentication | Implemented: required external Copilot token is passed to the documented SDK `GitHubToken` option; actual account access remains runtime-verified. |
| Model list | Account-specific; query `CopilotClient.ListModelsAsync()` and verify exact IDs for each user-provided label. `Auto` maps to the native `"auto"` selector. |
| Provider fallback | Implemented: opt-in and ordered for eligible pre-dispatch failures; no reliable Copilot classification signal is verified, so those failures remain ineligible and fail closed. |
| Package set | `Microsoft.Agents.AI.GitHub.Copilot 1.28.0` declares SDK 1.0.14 as its minimum; `Template.Ai` pins 1.0.34. Restore confirms SDK compile assets are private from `Template.Ai.Tests` while runtime assets flow. |
