using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Template.Ai.Configuration;
using Template.Ai.Extensions;
using Template.Ai.Factories;
using Template.Ai.Providers.GitHubCopilot;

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
        Assert.DoesNotContain(services, descriptor =>
            descriptor.ServiceType == typeof(AgentFactory) &&
            descriptor.ServiceType == typeof(IGitHubCopilotBackend));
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

    private static IConfiguration BuildConfiguration(
        string? enabled,
        string model = "Auto",
        bool includeSelection = true)
    {
        var values = new Dictionary<string, string?>();
        if (enabled is not null)
        {
            values[$"{AgentOptions.ProviderSectionName}:Enabled"] = enabled;
            if (includeSelection)
            {
                values[$"{AgentOptions.ProviderSectionName}:Provider"] = "GitHubCopilot";
                values[$"{AgentOptions.ProviderSectionName}:Model"] = model;
            }
        }        

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }
}
