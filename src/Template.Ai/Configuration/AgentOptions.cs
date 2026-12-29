using Template.Model.Agent;

namespace Template.Ai.Configuration;

public abstract class AgentOptions
{
    public static string ProviderSectionName { get; } = "Agents:GitHubCopilot";

    public bool Enabled { get; set; }

    public abstract AgentProvider Provider { get; }

    public AgentModel Model { get; set; }
}
