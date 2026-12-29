using Microsoft.Extensions.Logging;
using Template.Ai.Configuration;
using Template.Ai.Factories;
using Template.Ai.Providers.GitHubCopilot;
using Template.Model.Agent;

namespace Template.Ai.Tests.Diagnostics;

public class DiagnosticSanitizationTests
{
    [Fact]
    public async Task CatalogFailureLog_DoesNotIncludeProviderErrorsOrRequestContent()
    {
        var logger = new CapturingLogger<AgentFactory>();
        var backend = new FailingCatalogBackend();
        var factory = new AgentFactory(backend, logger);

        await Assert.ThrowsAsync<AgentConfigurationException>(() =>
            factory.CreateAsync<Request, Response>(
                new GitHubCopilotAgentOptions
                {
                    Enabled = true,
                    Model = AgentModel.Auto
                },
                request => request.Value,
                response => new Response(response),
                TestContext.Current.CancellationToken));

        var logs = string.Join(Environment.NewLine, logger.Messages);
        Assert.DoesNotContain("credential=secret", logs, StringComparison.Ordinal);
        Assert.DoesNotContain("sensitive request", logs, StringComparison.Ordinal);
        Assert.DoesNotContain("sensitive response", logs, StringComparison.Ordinal);
    }

    private sealed record Request(string Value);

    private sealed record Response(string Value);

    private sealed class FailingCatalogBackend : IGitHubCopilotBackend
    {
        public AgentProvider Provider => AgentProvider.GitHubCopilot;

        public AgentModel Model => AgentModel.Auto;

        public bool Enabled => true;

        public Task<IReadOnlyCollection<AgentModelDescriptor>> ListModelsAsync(CancellationToken cancellationToken) =>
            throw new InvalidOperationException("credential=secret; sensitive request; sensitive response");

        public Task<string> RunAsync(
            string prompt,
            string modelId,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            Messages.Add(formatter(state, exception));
    }
}
