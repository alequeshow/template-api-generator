# Backend Agent Contract

This contract is an internal C# library contract, not an HTTP API.

## IAgent<TData, TResult>

```csharp
public interface IAgent<TData, TResult>
    where TData : class
    where TResult : class
{
    Task<TResult> RunAsync(TData data, CancellationToken cancellationToken);
}
```

## AgentFactory

```csharp
public sealed class AgentFactory
{
    public Task<IAgent<TData, TResult>> CreateAsync<TData, TResult>(
        AgentOptions options,
        Func<TData, string> inputFormatter,
        Func<string, TResult> resultParser,
        CancellationToken cancellationToken = default)
        where TData : class
        where TResult : class;
}
```

The generic contract and factory do not expose provider SDK types or universal conversion methods. Each
feature-specific caller supplies input and result conversion functions; provider SDK response types remain
inside `Template.Ai`.

`AgentOptions` contains the requested provider and model. `AgentModel.Auto` is translated by the provider adapter
to its native automatic-selection value when supported. An unsupported `Auto` selection fails explicitly and is
never replaced with a named model.

Named model enum values resolve to exact IDs from the authenticated provider catalog. Missing or ambiguous
catalog entries fail without model fallback. The current factory uses only the Copilot backend.

## Pending Provider Routing and Authentication

Provider-specific options and registrations must allow multiple enabled providers without adding fields to
the shared `AgentOptions`. The requested provider must be registered and enabled. A Copilot provider requires
an externally supplied, nonblank, non-placeholder `Agents:GitHubCopilot:AuthorizationToken`; startup
validation must not expose it, and the adapter must pass it to the SDK client. This behavior is not yet
implemented.

Provider fallback is opt-in. During creation or before dispatch, a positively identified quota/credit or
subscription/entitlement restriction permits attempting other enabled, registered providers in configured
order with their own models. A missing or invalid token, invalid selection, unavailable model, cancellation,
or ambiguous/unclassified failure does not. Fail closed if the provider cannot reliably classify the failure.
No fallback is permitted after dispatch. Exhausting alternatives produces a sanitized failure, never a result.
Only Copilot is currently implemented; exercise alternative routing with fakes.

## Cancellation

- A cancelled token before dispatch causes a cancelled task/outcome and no provider request.
- Cancellation during execution is propagated to the provider operation.
- Cancellation is not converted into a successful `TResult`.

## Failures

Provider, authentication, and unavailable-model failures are surfaced as clear application exceptions or
cancellation outcomes. Exception text and logs must not include credentials or sensitive input/result content.

## Explicitly Excluded

- HTTP endpoints
- Agent data persistence
- Provider SDK types in public signatures
- Tools or privileged actions
- MCP servers
- Shell, file, or URL capability
- Universal serialization or conversion
