using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging.Abstractions;
using Template.Ai.Configuration;
using Template.Ai.Factories;
using Template.Ai.Providers.GitHubCopilot;
using Template.Model.Agent;

namespace Template.Ai.Tests.Factories;

public class AgentFactoryTests
{
    [Fact]
    public async Task CreateAsync_ResolvesCatalogAndRunsTypedAgent()
    {
        var backend = new FakeBackend([new AgentModelDescriptor("mai-id", "MAI Code 2")])
        {
            Response = "generated result"
        };
        var factory = CreateFactory(backend);
        var options = new GitHubCopilotAgentOptions
        {
            Enabled = true,
            Model = AgentModel.MaiCode2
        };

        var agent = await factory.CreateAsync<AgentRequest, AgentResult>(
            options,
            request => request.Value,
            value => new AgentResult(value),
            TestContext.Current.CancellationToken);
        var result = await agent.RunAsync(new AgentRequest("prompt"), TestContext.Current.CancellationToken);

        Assert.Equal("mai-id", backend.SelectedModelId);
        Assert.Equal("prompt", backend.Prompt);
        Assert.Equal("generated result", result.Value);
    }

    [Fact]
    public async Task CreateAsync_UnavailableModel_FailsWithoutFallback()
    {
        var backend = new FakeBackend([new AgentModelDescriptor("auto", "Automatic")]);
        var factory = CreateFactory(backend);

        await Assert.ThrowsAsync<NotSupportedException>(() => factory.CreateAsync<AgentRequest, AgentResult>(
            EnabledOptions(AgentModel.MaiCode2),
            request => request.Value,
            value => new AgentResult(value),
            TestContext.Current.CancellationToken));

        Assert.Null(backend.SelectedModelId);
    }

    [Fact]
    public async Task CreateAsync_RejectsUnknownProviderBeforeCatalogLookup()
    {
        var backend = new FakeBackend([]);
        var factory = CreateFactory(backend);
        var options = InvalidOptions(AgentModel.Auto);

        await Assert.ThrowsAsync<AgentConfigurationException>(() => factory.CreateAsync<AgentRequest, AgentResult>(
            options,
            request => request.Value,
            value => new AgentResult(value),
            TestContext.Current.CancellationToken));

        Assert.Equal(0, backend.CatalogCalls);
    }

    [Fact]
    public async Task CreateAsync_CatalogFailureIsSanitized()
    {
        var backend = new FakeBackend([]) { CatalogException = new InvalidOperationException("secret-token") };
        var factory = CreateFactory(backend);

        var exception = await Assert.ThrowsAsync<AgentConfigurationException>(() => factory.CreateAsync<AgentRequest, AgentResult>(
            EnabledOptions(AgentModel.Auto),
            request => request.Value,
            value => new AgentResult(value),
            TestContext.Current.CancellationToken));

        Assert.DoesNotContain("secret-token", exception.Message);
    }

    [Fact]
    [SuppressMessage("xUnit", "xUnit1051", Justification = "This test must pass an already-canceled token.")]
    public async Task RunAsync_CancellationIsPropagated()
    {
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();
        var backend = new FakeBackend([new AgentModelDescriptor("auto", "Automatic")]);
        var factory = CreateFactory(backend);
        var agent = await factory.CreateAsync<AgentRequest, AgentResult>(
            EnabledOptions(AgentModel.Auto),
            request => request.Value,
            value => new AgentResult(value),
            TestContext.Current.CancellationToken);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            agent.RunAsync(new AgentRequest("prompt"), cancellationSource.Token));
        Assert.Equal(0, backend.RunCalls);
    }

    [Fact]
    public async Task RunAsync_CancellationDuringExecutionIsPropagated()
    {
        using var cancellationSource = new CancellationTokenSource();
        var backend = new FakeBackend([new AgentModelDescriptor("auto", "Automatic")])
        {
            WaitForCancellation = true
        };
        var factory = CreateFactory(backend);
        var agent = await factory.CreateAsync<AgentRequest, AgentResult>(
            EnabledOptions(AgentModel.Auto),
            request => request.Value,
            value => new AgentResult(value),
            TestContext.Current.CancellationToken);
        var run = agent.RunAsync(new AgentRequest("prompt"), cancellationSource.Token);

        await backend.RunStarted.Task.WaitAsync(TestContext.Current.CancellationToken);
        cancellationSource.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
    }

    [Fact]
    public async Task RunAsync_ProviderFailureIsSanitized()
    {
        var backend = new FakeBackend([new AgentModelDescriptor("auto", "Automatic")])
        {
            RunException = new InvalidOperationException("secret-token")
        };
        var factory = CreateFactory(backend);
        var agent = await factory.CreateAsync<AgentRequest, AgentResult>(
            EnabledOptions(AgentModel.Auto),
            request => request.Value,
            value => new AgentResult(value),
            TestContext.Current.CancellationToken);

        var exception = await Assert.ThrowsAsync<AgentExecutionException>(() =>
            agent.RunAsync(new AgentRequest("prompt"), TestContext.Current.CancellationToken));

        Assert.DoesNotContain("secret-token", exception.Message);
    }

    private static AgentFactory CreateFactory(FakeBackend backend) =>
        new(backend, NullLogger<AgentFactory>.Instance);

    private static AgentOptions EnabledOptions(AgentModel model) => new GitHubCopilotAgentOptions
    {
        Enabled = true,
        Model = model
    };

    private static InvalidAgentProviderOptions InvalidOptions(AgentModel model) => new InvalidAgentProviderOptions
    {
        Enabled = true,
        Model = model
    };

    private sealed record AgentRequest(string Value);

    private sealed record AgentResult(string Value);

    private sealed class InvalidAgentProviderOptions : AgentOptions
    {
        public static new string ProviderSectionName { get; } = "Agents:InvalidAgenteProvider";

        public override AgentProvider Provider => (AgentProvider)int.MaxValue;
    }

    private sealed class FakeBackend(IReadOnlyCollection<AgentModelDescriptor> catalog) : IGitHubCopilotBackend
    {
        public int CatalogCalls { get; private set; }

        public Exception? CatalogException { get; init; }

        public Exception? RunException { get; init; }

        public string Response { get; init; } = string.Empty;

        public bool WaitForCancellation { get; init; }

        public TaskCompletionSource RunStarted { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int RunCalls { get; private set; }

        public string? SelectedModelId { get; private set; }

        public string? Prompt { get; private set; }

        public Task<IReadOnlyCollection<AgentModelDescriptor>> ListModelsAsync(CancellationToken cancellationToken)
        {
            CatalogCalls++;
            if (CatalogException is not null)
            {
                throw CatalogException;
            }

            return Task.FromResult(catalog);
        }

        public async Task<string> RunAsync(
            string prompt,
            string modelId,
            CancellationToken cancellationToken)
        {
            RunCalls++;
            SelectedModelId = modelId;
            Prompt = prompt;
            RunStarted.TrySetResult();
            if (RunException is not null)
            {
                throw RunException;
            }

            if (WaitForCancellation)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            return Response;
        }
    }
}
