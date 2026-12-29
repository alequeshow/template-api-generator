using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Template.Ai.Configuration;
using Template.Ai.Interfaces;
using Template.Ai.Providers;
using Template.Ai.Providers.GitHubCopilot;
using Template.Model.Agent;

namespace Template.Ai.Factories;

/// <summary>Creates provider-independent typed agents from externally supplied options.</summary>
/// <remarks>Input and result conversion remain feature-owned; this factory does not define universal conversion.</remarks>
public sealed class AgentFactory
{
    private readonly IReadOnlyCollection<IAgentProviderBackend> _backends;
    private readonly FallbackAgentOptions _fallback;
    private readonly ILogger<AgentFactory> _logger;

    internal AgentFactory(IGitHubCopilotBackend backend, ILogger<AgentFactory> logger)
    {
        _backends = [backend];
        _fallback = new FallbackAgentOptions();
        _logger = logger;
    }

    internal AgentFactory(
        IAgentProviderBackend[] backends,
        IOptions<FallbackAgentOptions> fallback,
        ILogger<AgentFactory> logger)
    {
        _backends = backends;
        _fallback = fallback.Value;
        _logger = logger;
    }

    public AgentFactory(
        IServiceProvider services,
        IOptions<FallbackAgentOptions> fallback,
        ILogger<AgentFactory> logger)
    {
        ArgumentNullException.ThrowIfNull(services);
        _backends = services.GetServices<IAgentProviderBackend>().ToArray();
        _fallback = fallback.Value;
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

        var requested = _backends.FirstOrDefault(backend =>
            backend.Provider == options.Provider &&
            backend.Enabled);
        if (requested is null)
        {
            throw new AgentConfigurationException(
                "The requested agent provider is disabled or is not registered.");
        }

        try
        {
            return await CreateWithBackendAsync<TData, TResult>(
                requested,
                options.Model,
                inputFormatter,
                resultParser,
                cancellationToken);
        }
        catch (AgentProviderFailureException exception)
            when (IsEligibleFallbackFailure(exception) && _fallback.Enabled)
        {
            return await TryFallbackAsync<TData, TResult>(
                options.Provider,
                inputFormatter,
                resultParser,
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is InvalidOperationException ||
                                          exception is NotSupportedException ||
                                          exception is AgentConfigurationException)
        {
            throw;
        }
    }

    private async Task<IAgent<TData, TResult>> TryFallbackAsync<TData, TResult>(
        AgentProvider requestedProvider,
        Func<TData, string> inputFormatter,
        Func<string, TResult> resultParser,
        CancellationToken cancellationToken)
        where TData : class
        where TResult : class
    {
        ValidateFallback();

        foreach (var provider in _fallback.Providers.Distinct())
        {
            if (provider == requestedProvider)
            {
                continue;
            }

            var alternative = _backends.FirstOrDefault(backend =>
                backend.Provider == provider &&
                backend.Enabled);
            if (alternative is null)
            {
                continue;
            }

            try
            {
                return await CreateWithBackendAsync<TData, TResult>(
                    alternative,
                    alternative.Model,
                    inputFormatter,
                    resultParser,
                    cancellationToken);
            }
            catch (AgentProviderFailureException exception)
            {
                if (IsEligibleFallbackFailure(exception))
                {
                    continue;
                }

                throw;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception)
            {
                throw;
            }
        }

        throw new AgentConfigurationException(
            "No eligible registered agent provider completed configuration.");
    }

    private async Task<IAgent<TData, TResult>> CreateWithBackendAsync<TData, TResult>(
        IAgentProviderBackend backend,
        AgentModel model,
        Func<TData, string> inputFormatter,
        Func<string, TResult> resultParser,
        CancellationToken cancellationToken)
        where TData : class
        where TResult : class
    {
        IReadOnlyCollection<AgentModelDescriptor> catalog;
        try
        {
            catalog = await backend.ListModelsAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (AgentProviderFailureException)
        {
            throw;
        }
        catch (Exception)
        {
            _logger.LogWarning(
                "Agent model catalog lookup failed for configured model {Model}.",
                model);
            throw new AgentConfigurationException(
                "The configured agent model could not be verified against the account catalog.");
        }

        var modelId = AgentModelResolver.Resolve(model, catalog);
        return new GitHubCopilotAgent<TData, TResult>(
            backend,
            modelId,
            inputFormatter,
            resultParser);
    }

    private void ValidateFallback()
    {
        if (_fallback.Providers.Length == 0)
        {
            return;
        }

        if (_fallback.Providers.Length != _fallback.Providers.Distinct().Count())
        {
            throw new AgentConfigurationException(
                "The agent fallback provider order contains duplicate entries.");
        }

    }

    private static bool IsEligibleFallbackFailure(AgentProviderFailureException exception) =>
        exception.Kind is AgentProviderFailureKind.QuotaOrCredit
            or AgentProviderFailureKind.SubscriptionOrEntitlement;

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
