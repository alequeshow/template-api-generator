using Microsoft.Extensions.Logging;
using Template.Ai.Configuration;
using Template.Ai.Interfaces;
using Template.Ai.Providers.GitHubCopilot;
using Template.Model.Agent;

namespace Template.Ai.Factories;

/// <summary>Creates provider-independent typed agents from externally supplied options.</summary>
/// <remarks>Input and result conversion remain feature-owned; this factory does not define universal conversion.</remarks>
public sealed class AgentFactory
{
    private readonly IGitHubCopilotBackend _backend;
    private readonly ILogger<AgentFactory> _logger;

    internal AgentFactory(IGitHubCopilotBackend backend, ILogger<AgentFactory> logger)
    {
        _backend = backend;
        _logger = logger;
    }

    /// <summary>Creates an agent after validating its provider and resolving its model from the account catalog.</summary>
    /// <param name="options">Provider selection and externally supplied, validated settings.</param>
    /// <param name="inputFormatter">Feature-specific conversion from request data to a prompt.</param>
    /// <param name="resultParser">Feature-specific conversion from response text to the result type.</param>
    /// <param name="cancellationToken">Cancels model catalog lookup.</param>
    public async Task<IAgent<TData, TResult>> CreateAsync<TData, TResult>(
        AgentOptions options,
        Func<TData, string> inputFormatter,
        Func<string, TResult> resultParser,
        CancellationToken cancellationToken = default)
        where TData : class
        where TResult : class
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(inputFormatter);
        ArgumentNullException.ThrowIfNull(resultParser);

        Validate(options);
        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyCollection<AgentModelDescriptor> catalog;
        try
        {
            catalog = await _backend.ListModelsAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            _logger.LogWarning(
                "GitHub Copilot model catalog lookup failed for configured model {Model}.",
                options.Model);
            throw new AgentConfigurationException(
                "The configured GitHub Copilot model could not be verified against the account catalog.");
        }

        var modelId = AgentModelResolver.Resolve(options.Model, catalog);
        return new GitHubCopilotAgent<TData, TResult>(
            _backend,
            modelId,
            inputFormatter,
            resultParser);
    }

    private static void Validate(AgentOptions options)
    {
        if (!options.Enabled)
        {
            throw new AgentConfigurationException("The agent integration is disabled.");
        }

        if (!Enum.IsDefined(options.Provider) || options.Provider == AgentProvider.Unspecified)
        {
            throw new AgentConfigurationException("The configured agent provider is not supported.");
        }

        if (!Enum.IsDefined(options.Model) || options.Model == AgentModel.Unspecified)
        {
            throw new AgentConfigurationException("The configured agent model is not supported.");
        }        
    }
}
