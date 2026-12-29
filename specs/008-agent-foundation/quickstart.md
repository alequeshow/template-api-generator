# Quickstart Validation Guide

## Prerequisites

- .NET 10 SDK compatible with the solution.
- A GitHub Copilot subscription and authentication via supported external token/environment credentials.
  The adapter uses an ephemeral SDK home, so it does not reuse a stored `~/.copilot` login.
- Account access to the selected model. The factory checks the authenticated account's catalog and uses its
  returned ID; it does not accept a guessed ID.
- The Copilot SDK is used only inside `Template.Ai`; consuming projects must not receive SDK compile assets.

## Repository Checks

```powershell
dotnet build ApiGenerator.sln
dotnet test ApiGenerator.sln --no-build
```

Expected result:

- The existing solution continues to build and test.
- The new foundation has no effect unless explicitly enabled.

## Configuration Validation

Representative section:

```json
{
  "Agent": {
    "GitHubCopilot": {
      "Enabled": true,
      "Provider": "GitHubCopilot",
      "Model": "Auto",
      "FusionTier": "High"
    }
  }
}
```

Validation scenarios:

1. Enabled with all required settings and an authenticated runtime: one representative reference-type request
   returns through `IAgent<TData, TResult>`.
2. Disabled or absent: existing workflows start and run normally.
3. Missing required settings while enabled: startup reports a configuration error without secret values.
4. Unsupported provider/model or incompatible pair: factory creation rejects without fallback.
5. `AgentModel.Auto`: provider adapter selects the provider's native automatic model value; unsupported `Auto`
   fails rather than falling back.
6. Pre-cancelled token: no provider request is dispatched.
7. Cancellation during execution: returned result is cancellation, never success.
8. Authentication failure, unavailable model, or provider failure: clear sanitized failure.

## Security and Scope Checks

- Inspect `Template.Ai` registrations to confirm no tools or MCP server entries are configured.
- Confirm provider SDK types do not appear in public `Template.Ai.Interfaces` signatures.
- Reference `Template.Ai` from a consumer project and confirm Copilot SDK types are not compile-time accessible,
  while the SDK runtime dependency remains present for agent execution.
- Resolve each requested model label to one exact account-catalog ID. Treat Copilot Fusion as an optional
  `Auto` routing preference; the resolved .NET SDK 1.0.34 exposes the required Fusion tier option.
- The SDK requires an explicit `AvailableTools` list in `CopilotClientMode.Empty`; this implementation passes an
  empty list and an empty MCP-server map. Its unique temporary `BaseDirectory` is removed when the client is
  disposed.
- Search diagnostics and logs for credential, request, and result disclosure.
- Confirm no database migration, application endpoint, frontend route, or persistence store is introduced.

## Live Provider Scenario

To query the authenticated account's model catalog without submitting a prompt:

```powershell
$env:RUN_COPILOT_MODEL_CATALOG_TESTS = "1"
dotnet test tests\Template.Ai.Tests\Template.Ai.Tests.csproj --filter FullyQualifiedName~CopilotCatalogVerificationTests --output detailed
Remove-Item Env:RUN_COPILOT_MODEL_CATALOG_TESTS
```

The test prints only the requested model labels and returned IDs (or `not available`). The local runtime did not
complete this catalog check during implementation, so no account-specific model ID is claimed here.

The conditional integration test uses `Auto` and typed request/result pairs. Enable it only when the local
Copilot runtime is authenticated and a model request is intended:

```powershell
$env:RUN_COPILOT_INTEGRATION_TESTS = "1"
dotnet test tests\Template.Ai.Tests\Template.Ai.Tests.csproj --filter FullyQualifiedName~GitHubCopilotAgentIntegrationTests
Remove-Item Env:RUN_COPILOT_INTEGRATION_TESTS
```

The test is successful only if the result crosses the common contract and no provider-specific type appears at
the caller. Provider access failures must be reported rather than fabricated or substituted.
