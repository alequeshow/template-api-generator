using Template.Model.Agent;

namespace Template.Ai.Configuration;

public sealed class GitHubCopilotAgentOptions : AgentOptions
{
    public static string ProviderSectionName { get; } = "Agents:GitHubCopilot";

    public override AgentProvider Provider => AgentProvider.GitHubCopilot;

    public string? AuthorizationToken { get; set; }
}
