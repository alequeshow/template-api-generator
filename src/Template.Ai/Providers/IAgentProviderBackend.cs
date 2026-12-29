using Template.Ai.Factories;
using Template.Model.Agent;

namespace Template.Ai.Providers;

internal interface IAgentProviderBackend
{
    AgentProvider Provider { get; }

    AgentModel Model { get; }

    bool Enabled { get; }

    Task<IReadOnlyCollection<AgentModelDescriptor>> ListModelsAsync(
        CancellationToken cancellationToken);

    Task<string> RunAsync(
        string prompt,
        string modelId,
        CancellationToken cancellationToken);
}
