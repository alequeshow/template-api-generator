# Quickstart Validation Guide

## Prerequisites

- .NET 10 SDK compatible with the solution.
- A GitHub Copilot subscription and supported authentication. The adapter uses an ephemeral SDK home,
  passes the externally configured token through `CopilotClientOptions.GitHubToken`, and does not reuse a
  stored `~/.copilot` login.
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

The API configuration is disabled by default:

```json
{
  "Agents": {
    "GitHubCopilot": {
      "Enabled": false,
      "Model": "Auto",
      "AuthorizationToken": ""
    },
    "Fallback": {
      "Enabled": false,
      "Providers": []
    }
  }
}
```

For the API host, supply `Agents:GitHubCopilot:AuthorizationToken` through .NET user secrets or
`Agents__GitHubCopilot__AuthorizationToken` through the deployment environment, analogous to the MongoDB
connection-string secret. Do not put an actual token in appsettings, source, logs, or specifications. An empty
value or a literal placeholder such as `<User Secret Set>` does not satisfy enabled-provider validation.
Set `Agents:GitHubCopilot:Enabled` to true only after setting the secret. When running directly, configure the
API project's user secrets as documented in the root README; for containers, provide the environment variable
to the API process using the deployment's secret mechanism. Existing Docker Compose does not yet forward it.

The opt-in fallback list contains provider names in preference order; Copilot is currently the only real
provider. Selecting fallback may send a subsequent request to a different provider. Only positively classified
quota or entitlement failures before dispatch qualify; unknown Copilot SDK errors currently fail closed, and a
dispatched request is never retried.

Validation scenarios for the implemented behavior:

1. Enabled with all required settings and an authenticated runtime: one representative reference-type request
   returns through `IAgent<TData, TResult>`.
2. Disabled or absent: existing workflows start and run normally.
3. Missing required settings while enabled: startup reports a configuration error without secret values.
4. Unsupported or disabled requested provider, invalid credentials, unavailable model, cancellation, or
   unclassified failure: creation rejects without fallback.
5. `AgentModel.Auto`: provider adapter selects the SDK's native `"auto"` value without requiring an `auto`
   row in the concrete-model catalog; runtime rejection does not trigger a named-model fallback.
6. Pre-cancelled token: no provider request is dispatched.
7. Cancellation during execution: returned result is cancellation, never success.
8. Authentication failure, unavailable model, or provider failure: clear sanitized failure.
9. Enabled Copilot with a missing, blank, or placeholder token: startup validation fails without exposing it.
10. A fake provider reports a positively classified quota/entitlement restriction before dispatch: opt-in
    fallback attempts enabled registered alternatives in configured order with their own models; exhausted
    alternatives fail safely. With fallback disabled or after dispatch, no alternative is attempted.

## Security and Scope Checks

- Inspect `Template.Ai` registrations to confirm no tools or MCP server entries are configured.
- Confirm provider SDK types do not appear in public `Template.Ai.Interfaces` signatures.
- Reference `Template.Ai` from a consumer project and confirm Copilot SDK types are not compile-time accessible,
  while the SDK runtime dependency remains present for agent execution.
- Resolve each named model label to one exact account-catalog ID; `Auto` uses the native `"auto"` selector.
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

Both conditional live tests read the credential from `COPILOT_GITHUB_TOKEN` and bind it into
`Agents:GitHubCopilot:AuthorizationToken` themselves. They do not read API user secrets or
`Agents__GitHubCopilot__AuthorizationToken` directly, so configuring only either API setting does not supply
their token. Set `COPILOT_GITHUB_TOKEN` securely in the test process environment when account access is
available; do not put the value in command history or committed files. The integration test uses `Auto` and
typed request/result pairs:

The test launch profile does not set credentials or enable live calls automatically. Set the applicable
`RUN_COPILOT_MODEL_CATALOG_TESTS` or `RUN_COPILOT_INTEGRATION_TESTS` flag explicitly for the test process.

```powershell
$env:RUN_COPILOT_INTEGRATION_TESTS = "1"
dotnet test tests\Template.Ai.Tests\Template.Ai.Tests.csproj --filter FullyQualifiedName~GitHubCopilotAgentIntegrationTests
Remove-Item Env:RUN_COPILOT_INTEGRATION_TESTS
```

The test is successful only if the result crosses the common contract and no provider-specific type appears at
the caller. Provider access failures must be reported rather than fabricated or substituted.
