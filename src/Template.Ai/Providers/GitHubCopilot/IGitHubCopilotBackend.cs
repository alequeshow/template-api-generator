using Template.Ai.Factories;

namespace Template.Ai.Providers.GitHubCopilot;

internal interface IGitHubCopilotBackend
{
    Task<IReadOnlyCollection<AgentModelDescriptor>> ListModelsAsync(CancellationToken cancellationToken);

    Task<string> RunAsync(
        string prompt,
        string modelId,
        CancellationToken cancellationToken);
}
