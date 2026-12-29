using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Template.Ai.Configuration;
using Template.Ai.Factories;
using Template.Ai.Providers;
using Template.Ai.Providers.GitHubCopilot;
using Template.Model.Agent;

namespace Template.Ai.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAiServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddGithubCopilotAgent(configuration, out var copilotRegistered);

        services.AddOptions<FallbackAgentOptions>()
            .Bind(configuration.GetSection("Agents:Fallback"))
            .Validate(
                options => IsValidFallback(options)
                    && IsValidFallbackConfiguration(configuration),
                "The agent fallback configuration is invalid.")
            .ValidateOnStart();

        if(copilotRegistered)
            services.AddSingleton<AgentFactory>();

        return services;
    }
    private static IServiceCollection AddGithubCopilotAgent(
        this IServiceCollection services,
        IConfiguration configuration,
        out bool registered)
    {
        registered = false;
        var githubCopilotSection = configuration.GetSection(GitHubCopilotAgentOptions.ProviderSectionName);
        if (!githubCopilotSection.GetValue<bool>(nameof(AgentOptions.Enabled)))
        {
            return services;
        }

        services.AddOptions<GitHubCopilotAgentOptions>()
            .Bind(githubCopilotSection)
            .Validate(IsValid, "The GitHub Copilot agent configuration is invalid.")
            .ValidateOnStart();

        services.AddSingleton<IGitHubCopilotBackend, GitHubCopilotBackend>();
        services.AddSingleton<IAgentProviderBackend>(provider =>
            provider.GetRequiredService<IGitHubCopilotBackend>());

        registered = true;

        return services;
    }

    private static bool IsValid(GitHubCopilotAgentOptions options) =>
        options.Enabled
        && Enum.IsDefined(options.Provider)
        && options.Provider != AgentProvider.Unspecified
        && Enum.IsDefined(options.Model)
        && options.Model != AgentModel.Unspecified
        && IsValidAuthorizationToken(options.AuthorizationToken);

    private static bool IsValidAuthorizationToken(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        var trimmed = token.Trim();
        return !(trimmed.StartsWith('<') && trimmed.EndsWith('>'));
    }

    private static bool IsValidFallback(FallbackAgentOptions options)
    {
        if (!options.Enabled)
        {
            return true;
        }

        if (options.Providers.Length != options.Providers.Distinct().Count())
        {
            return false;
        }

        return options.Providers.All(provider =>
            Enum.IsDefined(provider) &&
            provider != AgentProvider.Unspecified);
    }

    private static bool IsValidFallbackConfiguration(IConfiguration configuration)
    {
        var fallbackSection = configuration.GetSection("Agents:Fallback");
        if (!fallbackSection.GetValue<bool>("Enabled"))
        {
            return true;
        }

        var entries = fallbackSection
            .GetSection("Providers")
            .GetChildren()
            .Select(section => section.Value)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .ToArray();

        if (entries.Length != entries.Distinct(StringComparer.OrdinalIgnoreCase).Count())
        {
            return false;
        }

        return entries.All(entry =>
            Enum.TryParse<AgentProvider>(entry, ignoreCase: true, out var provider)
            && Enum.IsDefined(provider)
            && provider != AgentProvider.Unspecified);
    }
}
