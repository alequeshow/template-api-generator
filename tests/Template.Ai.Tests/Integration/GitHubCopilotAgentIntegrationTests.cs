using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Template.Ai.Configuration;
using Template.Ai.Extensions;
using Template.Ai.Factories;
using Template.Model.Agent;

namespace Template.Ai.Tests.Integration;

public class GitHubCopilotAgentIntegrationTests
{
    [Fact]
    public async Task Agent_CanRunAgainstAuthenticatedCopilotRuntime()
    {
        if (!string.Equals(
                Environment.GetEnvironmentVariable("RUN_COPILOT_INTEGRATION_TESTS"),
                "1",
                StringComparison.Ordinal))
        {
            Assert.Skip("Set RUN_COPILOT_INTEGRATION_TESTS=1 and authenticate the Copilot runtime to run this test.");
        }

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{AgentOptions.ProviderSectionName}:Enabled"] = "true",
                [$"{AgentOptions.ProviderSectionName}:Provider"] = nameof(AgentProvider.GitHubCopilot),
                [$"{AgentOptions.ProviderSectionName}:Model"] = nameof(AgentModel.Auto)
            })
            .Build();
        var services = new ServiceCollection();
        services.AddAiServices(configuration);

        await using var provider = services.BuildServiceProvider();
        var factory = provider.GetRequiredService<AgentFactory>();
        var agent = await factory.CreateAsync<AgentRequest, AgentResponse>(
            new GitHubCopilotAgentOptions
            {
                Enabled = true,
                Model = AgentModel.Auto
            },
            request => request.Value,
            response => new AgentResponse(response),
            TestContext.Current.CancellationToken);
        var result = await agent.RunAsync(
            new AgentRequest("Reply with the single word READY."),
            TestContext.Current.CancellationToken);

        Assert.False(string.IsNullOrWhiteSpace(result.Value));
    }

    private sealed record AgentRequest(string Value);

    private sealed record AgentResponse(string Value);
}
