using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Template.Ai.Configuration;
using Template.Ai.Factories;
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

        registered = true;

        return services;
    }

    private static bool IsValid(AgentOptions options) =>
        options.Enabled
        && Enum.IsDefined(options.Provider)
        && options.Provider != AgentProvider.Unspecified
        && Enum.IsDefined(options.Model)
        && options.Model != AgentModel.Unspecified;
}
