namespace Template.Ai;

internal enum AgentProviderFailureKind
{
    Other,
    QuotaOrCredit,
    SubscriptionOrEntitlement
}

internal sealed class AgentProviderFailureException(
    AgentProviderFailureKind kind,
    string message = "The agent provider reported an eligible pre-dispatch limitation.")
    : Exception(message)
{
    public AgentProviderFailureKind Kind { get; } = kind;
}
