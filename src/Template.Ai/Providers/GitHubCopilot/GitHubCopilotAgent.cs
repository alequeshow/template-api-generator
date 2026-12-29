using Template.Ai.Interfaces;
using Template.Ai.Providers;

namespace Template.Ai.Providers.GitHubCopilot;

internal sealed class GitHubCopilotAgent<TData, TResult>(
    IAgentProviderBackend backend,
    string modelId,
    Func<TData, string> inputFormatter,
    Func<string, TResult> resultParser) : IAgent<TData, TResult>
    where TData : class
    where TResult : class
{
    public async Task<TResult> RunAsync(TData data, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(data);
        cancellationToken.ThrowIfCancellationRequested();

        var prompt = inputFormatter(data)
            ?? throw new InvalidOperationException("The agent input formatter returned no prompt.");

        string response;
        try
        {
            response = await backend.RunAsync(prompt, modelId, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            throw new AgentExecutionException("The GitHub Copilot agent execution failed.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        return resultParser(response)
            ?? throw new InvalidOperationException("The agent result parser returned no result.");
    }
}
