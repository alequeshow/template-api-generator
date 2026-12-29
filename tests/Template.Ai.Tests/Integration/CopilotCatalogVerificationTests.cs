using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Template.Ai.Configuration;
using Template.Ai.Factories;
using Template.Ai.Providers.GitHubCopilot;
using Template.Model.Agent;

namespace Template.Ai.Tests.Integration;

public class CopilotCatalogVerificationTests
{
    [Fact]
    public async Task ListModels_ReportsRequestedCandidatesFromAuthenticatedCatalog()
    {
        if (!string.Equals(
                Environment.GetEnvironmentVariable("RUN_COPILOT_MODEL_CATALOG_TESTS"),
                "1",
                StringComparison.Ordinal))
        {
            Assert.Skip("Set RUN_COPILOT_MODEL_CATALOG_TESTS=1 to query the authenticated Copilot model catalog.");
        }

        var options = Options.Create(new GitHubCopilotAgentOptions
        {
            Enabled = true,
            Model = AgentModel.Auto,
            AuthorizationToken = Environment.GetEnvironmentVariable("COPILOT_GITHUB_TOKEN")
        });
        await using var backend = new GitHubCopilotBackend(
            NullLogger<GitHubCopilotBackend>.Instance,
            options);
        IReadOnlyCollection<AgentModelDescriptor> catalog;
        try
        {
            catalog = await backend.ListModelsAsync(TestContext.Current.CancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            Assert.Fail(
                $"The authenticated Copilot model catalog could not be queried ({exception.GetType().Name} in {exception.TargetSite?.DeclaringType?.Name}.{exception.TargetSite?.Name}).");
            return;
        }

        foreach (var label in new[] { "auto", "MAI Code 2", "Claude Sonnet 5.6", "Gemini Helium", "GPT-6.1 Terra" })
        {
            var matches = string.Equals(label, "auto", StringComparison.Ordinal)
                ? catalog.Where(model => string.Equals(model.Id, "auto", StringComparison.OrdinalIgnoreCase))
                : catalog.Where(model => string.Equals(model.Name, label, StringComparison.OrdinalIgnoreCase));
            var entries = matches.Select(model => $"{model.Name}={model.Id}").ToArray();
            Console.WriteLine($"{label}: {(entries.Length == 0 ? "not available" : string.Join(", ", entries))}");
        }
    }
}
