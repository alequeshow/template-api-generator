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
  to use its model catalog and Fusion routing API; both packages are implementation details of `Template.Ai`.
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

**Decision**: Authentication, runtime, and model availability must be checked by the runtime rather than
assumed at startup.

- The Copilot SDK requires a GitHub Copilot subscription or approved BYOK configuration.
- Standard usage may authenticate with stored logged-in user credentials, a GitHub token, or supported
  environment variables.
- The .NET SDK package provides a matching native runtime; the default stdio connection starts it as a child
  process, so no separately running CLI is required.
- `CopilotClientMode.Empty` requires a `BaseDirectory` or `SessionFs`, and every session must explicitly
  supply `AvailableTools`. The adapter supplies an empty allowed-tool set and uses a unique temporary
  `BaseDirectory`, deleting it when the DI-owned client is disposed so session state is not retained.
- Because this temporary home does not reuse an existing `~/.copilot` login, authentication must be available
  through supported external token/environment authentication; credentials are not copied into the temporary
  directory or added to `AgentOptions`.
- Startup validation verifies enabled integration settings without logging credentials. Authentication and the
  account model catalog are checked when the factory is asked to create an agent.
- Account/model availability is not guaranteed and must fail clearly for the selected model.

**Alternatives considered**:

- Reject agent startup merely because no provider credentials are present. Rejected because FR-009 requires
  unconfigured or disabled integration not to affect unrelated workflows.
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

`CopilotClient.ListModelsAsync()` returns the conversation model catalog for the authenticated account. The
resolved `GitHub.Copilot.SDK` 1.0.34 API includes both `ListModelsAsync()` and `CapiSessionOptions.FusionTier`;
the provider adapter can therefore set `FusionTier.Standard`, `.High`, or `.Max` for an `auto` session without
exposing these SDK types. Model
availability is account- and deployment-specific. The implementation resolves the requested enum to the
returned catalog ID at creation time and does not hardcode a candidate ID. A local catalog-only attempt did not
complete the runtime protocol handshake (`InvalidOperationException` with the configured runtime override and
`IOException` with the package-bundled runtime); no catalog entries were obtained. Account authentication and
candidate availability remain unverified and must not be claimed without a successful catalog check.

The SDK marks its Fusion routing enum as evaluation-only. Its use is isolated inside `Template.Ai` and the SDK
version is pinned to 1.0.34; consumers see only the library-owned `AgentFusionTier` enum.

Copilot Fusion is not a standalone model ID. It is a routing setting associated with the virtual `auto` model.
Represent it as an optional `AgentFusionTier` value in `Template.Ai`, not as an `AgentModel`, and map it to the
SDK's `FusionTier` inside the provider adapter. Reject Fusion configuration for any non-`Auto` model.

**Alternatives considered**:

- Hard-code guessed IDs from model display names. Rejected because the account catalog is authoritative and
  model IDs may differ from presentation labels.
- Use an unconstrained model string. Rejected because the approved contract preserves typed enum selection.
- Model Copilot Fusion as a normal `AgentModel`. Rejected because SDK documentation describes it as an Auto
  routing tier rather than a standalone model.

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

**Decision**: Use a normal `IOptions<AgentOptions>` binding under `Agent:GitHubCopilot`, conditional on
`Enabled`. Register the factory and provider adapter through dependency injection.

Required fields when enabled:

- `Enabled = true`
- `Provider = GitHubCopilot`
- `Model`
- A valid runtime/authentication prerequisite available through existing external configuration

No credential values belong in `appsettings.json`, source, or validation messages.

## Resolved Decisions and Remaining Verification

| Unknown | Resolution |
|---|---|
| Framework types and extension | Agent Framework `AIAgent`, `AsAIAgent`, provider extension package, and SDK runtime; the user approved SDK client construction inside `Template.Ai`. |
| Runtime prerequisite | Matching native Copilot runtime; SDK can bundle or locate it; a subscription or approved auth is required. |
| Authentication | Logged-in user, GitHub token, environment token, or BYOK; token values remain external. |
| Model list | Account-specific; query `CopilotClient.ListModelsAsync()` and verify exact IDs for each user-provided label. `Auto` maps to the native `"auto"` selector. |
| Copilot Fusion | `GitHub.Copilot.SDK` 1.0.34 supports `CapiSessionOptions.FusionTier` with standard/high/max settings for `auto`; expose a `Template.Ai` enum and map privately. |
| Package set | `Microsoft.Agents.AI.GitHub.Copilot 1.28.0` declares SDK 1.0.14 as its minimum; `Template.Ai` pins 1.0.34. Restore confirms SDK compile assets are private from `Template.Ai.Tests` while runtime assets flow. |
