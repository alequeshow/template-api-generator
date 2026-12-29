using Template.Model.Agent;

namespace Template.Ai.Configuration;

public sealed class FallbackAgentOptions
{
    public bool Enabled { get; set; }

    public AgentProvider[] Providers { get; set; } = [];
}
