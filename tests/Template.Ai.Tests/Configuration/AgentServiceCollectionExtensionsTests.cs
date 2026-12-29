using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Template.Ai.Configuration;
using Template.Ai.Extensions;
using Template.Ai.Factories;
using Template.Ai.Providers.GitHubCopilot;
using Microsoft.Extensions.Logging.Abstractions;
using Template.Model.Agent;

namespace Template.Ai.Tests.Configuration;

public class AgentServiceCollectionExtensionsTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("false")]
    public void AddAiServices_WhenDisabled_DoesNotRegisterProvider(string? enabled)
    {
        var services = new ServiceCollection();
        var configuration = BuildConfiguration(enabled);

        var result = services.AddAiServices(configuration);

        Assert.Same(services, result);
        Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == typeof(AgentFactory));
        Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == typeof(IGitHubCopilotBackend));
    }

    [Fact]
    public void AddAiServices_WhenEnabled_RequiresProviderAndModel()
    {
        var services = new ServiceCollection();
        services.AddAiServices(BuildConfiguration("true", includeSelection: false));
        using var provider = services.BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() =>
            provider.GetRequiredService<IOptions<GitHubCopilotAgentOptions>>().Value);
    }

    [Fact]
    public void AddAiServices_WhenEnabled_RegistersFactoryAndBackend()
    {
        var services = new ServiceCollection();
        services.AddAiServices(BuildConfiguration("true", model: "Auto"));

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(AgentFactory));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IGitHubCopilotBackend));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("<User Secret Set>")]
    public void AddAiServices_WhenEnabledRejectsMissingBlankOrPlaceholderToken(string? token)
    {
        var services = new ServiceCollection();
        services.AddAiServices(BuildConfiguration("true", model: "Auto", authorizationToken: token));
        using var provider = services.BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() =>
            provider.GetRequiredService<IOptions<GitHubCopilotAgentOptions>>().Value);
    }

    [Fact]
    public void AddAiServices_WhenEnabledBindsExternalToken()
    {
        var services = new ServiceCollection();
        services.AddAiServices(BuildConfiguration("true", model: "Auto", authorizationToken: "external-token"));
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<GitHubCopilotAgentOptions>>().Value;

        Assert.Equal("external-token", options.AuthorizationToken);
    }

    [Fact]
    public async Task AddAiServices_WhenEnabledResolvesAgentFactory()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAiServices(BuildConfiguration("true", model: "Auto", authorizationToken: "external-token"));
        await using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<AgentFactory>());
    }

    [Theory]
    [InlineData("GitHubCopilot", "GitHubCopilot")]
    [InlineData("Unsupported", "")]
    public void AddAiServices_ValidatesFallbackOrder(
        string first,
        string second)
    {
        var values = new Dictionary<string, string?>
        {
            ["Agents:Fallback:Enabled"] = "true",
            ["Agents:Fallback:Providers:0"] = first
        };
        if (!string.IsNullOrEmpty(second))
        {
            values["Agents:Fallback:Providers:1"] = second;
        }

        var services = new ServiceCollection();
        services.AddAiServices(new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build());
        using var provider = services.BuildServiceProvider();

        if (string.Equals(first, "GitHubCopilot", StringComparison.Ordinal)
            && string.IsNullOrEmpty(second))
        {
            Assert.Equal(AgentProvider.GitHubCopilot,
                provider.GetRequiredService<IOptions<FallbackAgentOptions>>().Value
                    .Providers.Single());
        }
        else
        {
            Assert.Throws<OptionsValidationException>(() =>
                provider.GetRequiredService<IOptions<FallbackAgentOptions>>().Value);
        }
    }

    [Fact]
    public async Task GitHubCopilotBackend_ForwardsConfiguredTokenToClientOptions()
    {
        var options = Options.Create(new GitHubCopilotAgentOptions
        {
            Enabled = true,
            Model = AgentModel.Auto,
            AuthorizationToken = "external-token"
        });
        await using var backend = new GitHubCopilotBackend(
            NullLogger<GitHubCopilotBackend>.Instance,
            options);

        var clientOptions = typeof(GitHubCopilotBackend)
            .GetField("_clientOptions", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.GetValue(backend);
        var forwardedToken = clientOptions?
            .GetType()
            .GetProperty("GitHubToken")
            ?.GetValue(clientOptions) as string;

        Assert.True(
            string.Equals("external-token", forwardedToken, StringComparison.Ordinal),
            "The configured token was not forwarded to the Copilot client options.");
    }

    private static IConfiguration BuildConfiguration(
        string? enabled,
        string model = "Auto",
        bool includeSelection = true,
        string? authorizationToken = "external-token")
    {
        var values = new Dictionary<string, string?>();
        if (enabled is not null)
        {
            values[$"{GitHubCopilotAgentOptions.ProviderSectionName}:Enabled"] = enabled;
            if (includeSelection)
            {
                values[$"{GitHubCopilotAgentOptions.ProviderSectionName}:Provider"] = "GitHubCopilot";
                values[$"{GitHubCopilotAgentOptions.ProviderSectionName}:Model"] = model;
                values[$"{GitHubCopilotAgentOptions.ProviderSectionName}:AuthorizationToken"] = authorizationToken;
            }
        }        

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }
}
