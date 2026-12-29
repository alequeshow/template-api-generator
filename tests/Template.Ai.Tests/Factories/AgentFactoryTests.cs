using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Template.Ai;
using Template.Ai.Configuration;
using Template.Ai.Factories;
using Template.Ai.Providers;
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
        var alternative = new FakeProviderBackend((AgentProvider)2, AgentModel.Auto);
        var factory = CreateRoutingFactory([backend, alternative], true, (AgentProvider)2);
        var options = InvalidOptions(AgentModel.Auto);

        await Assert.ThrowsAsync<AgentConfigurationException>(() => factory.CreateAsync<AgentRequest, AgentResult>(
            options,
            request => request.Value,
            value => new AgentResult(value),
            TestContext.Current.CancellationToken));

        Assert.Equal(0, backend.CatalogCalls);
        Assert.Equal(0, alternative.CatalogCalls);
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

    [Fact]
    public async Task CreateAsync_FallbackDisabledDoesNotTryAlternative()
    {
        var requested = new FakeProviderBackend(AgentProvider.GitHubCopilot, AgentModel.Auto)
        {
            CatalogException = new AgentProviderFailureException(
                AgentProviderFailureKind.QuotaOrCredit)
        };
        var alternative = new FakeProviderBackend((AgentProvider)int.MaxValue, AgentModel.Auto);
        var factory = CreateRoutingFactory([requested, alternative], fallbackEnabled: false);

        await Assert.ThrowsAsync<AgentProviderFailureException>(() =>
            factory.CreateAsync<AgentRequest, AgentResult>(
                EnabledOptions(AgentModel.Auto),
                request => request.Value,
                value => new AgentResult(value),
                TestContext.Current.CancellationToken));

        Assert.Equal(1, requested.CatalogCalls);
        Assert.Equal(0, alternative.CatalogCalls);
    }

    [Fact]
    public async Task CreateAsync_DoesNotRetryRequestedProviderWhenListedAsAlternative()
    {
        var requested = new FakeProviderBackend(AgentProvider.GitHubCopilot, AgentModel.Auto)
        {
            CatalogException = new AgentProviderFailureException(AgentProviderFailureKind.QuotaOrCredit)
        };
        var alternative = new FakeProviderBackend((AgentProvider)2, AgentModel.Auto);
        var factory = CreateRoutingFactory(
            [requested, alternative],
            true,
            AgentProvider.GitHubCopilot,
            (AgentProvider)2);

        var agent = await factory.CreateAsync<AgentRequest, AgentResult>(
            EnabledOptions(AgentModel.Auto),
            request => request.Value,
            value => new AgentResult(value),
            TestContext.Current.CancellationToken);

        Assert.NotNull(agent);
        Assert.Equal(1, requested.CatalogCalls);
        Assert.Equal(1, alternative.CatalogCalls);
    }

    [Fact]
    public async Task CreateAsync_EligibleFallbackUsesAlternativeProviderAndModel()
    {
        var requested = new FakeProviderBackend(AgentProvider.GitHubCopilot, AgentModel.Auto)
        {
            CatalogException = new AgentProviderFailureException(
                AgentProviderFailureKind.QuotaOrCredit)
        };
        var alternative = new FakeProviderBackend((AgentProvider)2, AgentModel.MaiCode2)
        {
            Catalog = [new AgentModelDescriptor("mai-id", "MAI Code 2")]
        };
        var factory = CreateRoutingFactory([requested, alternative], true, (AgentProvider)2);

        var agent = await factory.CreateAsync<AgentRequest, AgentResult>(
            EnabledOptions(AgentModel.Auto),
            request => request.Value,
            value => new AgentResult(value),
            TestContext.Current.CancellationToken);
        var result = await agent.RunAsync(
            new AgentRequest("prompt"),
            TestContext.Current.CancellationToken);

        Assert.Equal(1, requested.CatalogCalls);
        Assert.Equal(1, alternative.CatalogCalls);
        Assert.Equal("mai-id", alternative.SelectedModelId);
        Assert.Equal("prompt", alternative.Prompt);
        Assert.Equal("generated result", result.Value);
    }

    [Fact]
    public async Task CreateAsync_UnclassifiedFailureDoesNotFallback()
    {
        var requested = new FakeProviderBackend(AgentProvider.GitHubCopilot, AgentModel.Auto)
        {
            CatalogException = new InvalidOperationException("unclassified")
        };
        var alternative = new FakeProviderBackend((AgentProvider)2, AgentModel.MaiCode2);
        var factory = CreateRoutingFactory([requested, alternative], true, (AgentProvider)2);

        await Assert.ThrowsAsync<AgentConfigurationException>(() =>
            factory.CreateAsync<AgentRequest, AgentResult>(
                EnabledOptions(AgentModel.Auto),
                request => request.Value,
                value => new AgentResult(value),
                TestContext.Current.CancellationToken));

        Assert.Equal(0, alternative.CatalogCalls);
    }

    [Fact]
    public async Task CreateAsync_EligibleFallbackTriesAlternativesInOrder()
    {
        var requested = new FakeProviderBackend(AgentProvider.GitHubCopilot, AgentModel.Auto)
        {
            CatalogException = new AgentProviderFailureException(AgentProviderFailureKind.QuotaOrCredit)
        };
        var firstAlternative = new FakeProviderBackend((AgentProvider)2, AgentModel.MaiCode2)
        {
            CatalogException = new AgentProviderFailureException(
                AgentProviderFailureKind.SubscriptionOrEntitlement)
        };
        var secondAlternative = new FakeProviderBackend((AgentProvider)3, AgentModel.GeminiHelium)
        {
            Catalog = [new AgentModelDescriptor("gemini-id", "Gemini Helium")]
        };
        var factory = CreateRoutingFactory(
            [requested, firstAlternative, secondAlternative],
            true,
            (AgentProvider)2,
            (AgentProvider)3);

        var agent = await factory.CreateAsync<AgentRequest, AgentResult>(
            EnabledOptions(AgentModel.Auto),
            request => request.Value,
            value => new AgentResult(value),
            TestContext.Current.CancellationToken);
        var result = await agent.RunAsync(
            new AgentRequest("prompt"),
            TestContext.Current.CancellationToken);

        Assert.Equal(1, requested.CatalogCalls);
        Assert.Equal(1, firstAlternative.CatalogCalls);
        Assert.Equal(1, secondAlternative.CatalogCalls);
        Assert.Equal("gemini-id", secondAlternative.SelectedModelId);
        Assert.Equal("generated result", result.Value);
        Assert.Equal(0, firstAlternative.RunCalls);
    }

    [Fact]
    public async Task CreateAsync_ExhaustedEligibleFallbackFailsWithoutRunningProvider()
    {
        var requested = new FakeProviderBackend(AgentProvider.GitHubCopilot, AgentModel.Auto)
        {
            CatalogException = new AgentProviderFailureException(AgentProviderFailureKind.QuotaOrCredit)
        };
        var firstAlternative = new FakeProviderBackend((AgentProvider)2, AgentModel.Auto)
        {
            CatalogException = new AgentProviderFailureException(
                AgentProviderFailureKind.SubscriptionOrEntitlement)
        };
        var secondAlternative = new FakeProviderBackend((AgentProvider)3, AgentModel.Auto)
        {
            CatalogException = new AgentProviderFailureException(AgentProviderFailureKind.QuotaOrCredit)
        };
        var factory = CreateRoutingFactory(
            [requested, firstAlternative, secondAlternative],
            true,
            (AgentProvider)2,
            (AgentProvider)3);

        await Assert.ThrowsAsync<AgentConfigurationException>(() =>
            factory.CreateAsync<AgentRequest, AgentResult>(
                EnabledOptions(AgentModel.Auto),
                request => request.Value,
                value => new AgentResult(value),
                TestContext.Current.CancellationToken));

        Assert.Equal(1, requested.CatalogCalls);
        Assert.Equal(1, firstAlternative.CatalogCalls);
        Assert.Equal(1, secondAlternative.CatalogCalls);
        Assert.Equal(0, requested.RunCalls + firstAlternative.RunCalls + secondAlternative.RunCalls);
    }

    [Fact]
    public async Task CreateAsync_SkipsDisabledAndUnregisteredFallbackProviders()
    {
        var requested = new FakeProviderBackend(AgentProvider.GitHubCopilot, AgentModel.Auto)
        {
            CatalogException = new AgentProviderFailureException(AgentProviderFailureKind.QuotaOrCredit)
        };
        var disabled = new FakeProviderBackend((AgentProvider)2, AgentModel.Auto)
        {
            Enabled = false
        };
        var available = new FakeProviderBackend((AgentProvider)4, AgentModel.Auto);
        var factory = CreateRoutingFactory(
            [requested, disabled, available],
            true,
            (AgentProvider)2,
            (AgentProvider)3,
            (AgentProvider)4);

        var agent = await factory.CreateAsync<AgentRequest, AgentResult>(
            EnabledOptions(AgentModel.Auto),
            request => request.Value,
            value => new AgentResult(value),
            TestContext.Current.CancellationToken);
        var result = await agent.RunAsync(
            new AgentRequest("prompt"),
            TestContext.Current.CancellationToken);

        Assert.Equal(0, disabled.CatalogCalls);
        Assert.Equal(1, available.CatalogCalls);
        Assert.Equal("generated result", result.Value);
    }

    [Fact]
    public async Task CreateAsync_DisabledRequestedProviderDoesNotUseFallback()
    {
        var requested = new FakeProviderBackend(AgentProvider.GitHubCopilot, AgentModel.Auto)
        {
            Enabled = false
        };
        var alternative = new FakeProviderBackend((AgentProvider)2, AgentModel.Auto);
        var factory = CreateRoutingFactory([requested, alternative], true, (AgentProvider)2);

        await Assert.ThrowsAsync<AgentConfigurationException>(() =>
            factory.CreateAsync<AgentRequest, AgentResult>(
                EnabledOptions(AgentModel.Auto),
                request => request.Value,
                value => new AgentResult(value),
                TestContext.Current.CancellationToken));

        Assert.Equal(0, requested.CatalogCalls);
        Assert.Equal(0, alternative.CatalogCalls);
    }

    [Fact]
    public async Task CreateAsync_UnavailableRequestedModelDoesNotUseFallback()
    {
        var requested = new FakeProviderBackend(AgentProvider.GitHubCopilot, AgentModel.Auto)
        {
            Catalog = [new AgentModelDescriptor("auto", "Automatic")]
        };
        var alternative = new FakeProviderBackend((AgentProvider)2, AgentModel.MaiCode2);
        var factory = CreateRoutingFactory([requested, alternative], true, (AgentProvider)2);

        await Assert.ThrowsAsync<NotSupportedException>(() =>
            factory.CreateAsync<AgentRequest, AgentResult>(
                EnabledOptions(AgentModel.MaiCode2),
                request => request.Value,
                value => new AgentResult(value),
                TestContext.Current.CancellationToken));

        Assert.Equal(1, requested.CatalogCalls);
        Assert.Equal(0, alternative.CatalogCalls);
    }

    [Fact]
    public async Task CreateAsync_PreCancelledRequestDoesNotQueryAnyProvider()
    {
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();
        var requested = new FakeProviderBackend(AgentProvider.GitHubCopilot, AgentModel.Auto);
        var alternative = new FakeProviderBackend((AgentProvider)2, AgentModel.Auto);
        var factory = CreateRoutingFactory([requested, alternative], true, (AgentProvider)2);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            factory.CreateAsync<AgentRequest, AgentResult>(
                EnabledOptions(AgentModel.Auto),
                request => request.Value,
                value => new AgentResult(value),
                cancellationSource.Token));

        Assert.Equal(0, requested.CatalogCalls);
        Assert.Equal(0, alternative.CatalogCalls);
    }

    [Fact]
    public async Task CreateAsync_IneligibleAlternativeFailureStopsFallback()
    {
        var requested = new FakeProviderBackend(AgentProvider.GitHubCopilot, AgentModel.Auto)
        {
            CatalogException = new AgentProviderFailureException(AgentProviderFailureKind.QuotaOrCredit)
        };
        var ineligible = new AgentProviderFailureException(AgentProviderFailureKind.Other);
        var firstAlternative = new FakeProviderBackend((AgentProvider)2, AgentModel.Auto)
        {
            CatalogException = ineligible
        };
        var secondAlternative = new FakeProviderBackend((AgentProvider)3, AgentModel.Auto);
        var factory = CreateRoutingFactory(
            [requested, firstAlternative, secondAlternative],
            true,
            (AgentProvider)2,
            (AgentProvider)3);

        var exception = await Assert.ThrowsAsync<AgentProviderFailureException>(() =>
            factory.CreateAsync<AgentRequest, AgentResult>(
                EnabledOptions(AgentModel.Auto),
                request => request.Value,
                value => new AgentResult(value),
                TestContext.Current.CancellationToken));

        Assert.Same(ineligible, exception);
        Assert.Equal(1, firstAlternative.CatalogCalls);
        Assert.Equal(0, secondAlternative.CatalogCalls);
    }

    [Fact]
    public async Task RunAsync_ExecutionFailureDoesNotFallbackAfterDispatch()
    {
        var requested = new FakeProviderBackend(AgentProvider.GitHubCopilot, AgentModel.Auto)
        {
            RunException = new InvalidOperationException("execution failure")
        };
        var alternative = new FakeProviderBackend((AgentProvider)2, AgentModel.Auto);
        var factory = CreateRoutingFactory([requested, alternative], true, (AgentProvider)2);
        var agent = await factory.CreateAsync<AgentRequest, AgentResult>(
            EnabledOptions(AgentModel.Auto),
            request => request.Value,
            value => new AgentResult(value),
            TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<AgentExecutionException>(() =>
            agent.RunAsync(new AgentRequest("prompt"), TestContext.Current.CancellationToken));

        Assert.Equal(1, requested.RunCalls);
        Assert.Equal(0, alternative.CatalogCalls);
        Assert.Equal(0, alternative.RunCalls);
    }

    [Fact]
    public async Task RunAsync_CancellationDoesNotFallbackAfterDispatch()
    {
        using var cancellationSource = new CancellationTokenSource();
        var requested = new FakeProviderBackend(AgentProvider.GitHubCopilot, AgentModel.Auto)
        {
            WaitForCancellation = true
        };
        var alternative = new FakeProviderBackend((AgentProvider)2, AgentModel.Auto);
        var factory = CreateRoutingFactory([requested, alternative], true, (AgentProvider)2);
        var agent = await factory.CreateAsync<AgentRequest, AgentResult>(
            EnabledOptions(AgentModel.Auto),
            request => request.Value,
            value => new AgentResult(value),
            TestContext.Current.CancellationToken);
        var run = agent.RunAsync(new AgentRequest("prompt"), cancellationSource.Token);

        await requested.RunStarted.Task.WaitAsync(TestContext.Current.CancellationToken);
        cancellationSource.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);

        Assert.Equal(1, requested.RunCalls);
        Assert.Equal(0, alternative.CatalogCalls);
        Assert.Equal(0, alternative.RunCalls);
    }

    private static AgentFactory CreateFactory(FakeBackend backend) =>
        new(backend, NullLogger<AgentFactory>.Instance);

    private static AgentFactory CreateRoutingFactory(
        IAgentProviderBackend[] backends,
        bool fallbackEnabled,
        params AgentProvider[] providers)
    {
        var fallback = Options.Create(new FallbackAgentOptions
        {
            Enabled = fallbackEnabled,
            Providers = fallbackEnabled ? providers : []
        });
        return new AgentFactory(backends, fallback, NullLogger<AgentFactory>.Instance);
    }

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

    private sealed class FakeProviderBackend(
        AgentProvider provider,
        AgentModel model) : IAgentProviderBackend
    {
        public AgentProvider Provider => provider;

        public AgentModel Model => model;

        public bool Enabled { get; init; } = true;

        public IReadOnlyCollection<AgentModelDescriptor> Catalog { get; init; } =
            [new AgentModelDescriptor("generated-id", "MAI Code 2")];

        public Exception? CatalogException { get; init; }

        public Exception? RunException { get; init; }

        public bool WaitForCancellation { get; init; }

        public int CatalogCalls { get; private set; }

        public int RunCalls { get; private set; }

        public string? SelectedModelId { get; private set; }

        public string? Prompt { get; private set; }

        public TaskCompletionSource RunStarted { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<IReadOnlyCollection<AgentModelDescriptor>> ListModelsAsync(
            CancellationToken cancellationToken)
        {
            CatalogCalls++;
            if (CatalogException is not null)
            {
                throw CatalogException;
            }

            return Task.FromResult(Catalog);
        }

        public async Task<string> RunAsync(
            string prompt,
            string modelId,
            CancellationToken cancellationToken)
        {
            RunCalls++;
            Prompt = prompt;
            SelectedModelId = modelId;
            RunStarted.TrySetResult();
            if (RunException is not null)
            {
                throw RunException;
            }

            if (WaitForCancellation)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            return "generated result";
        }
    }

    private sealed class InvalidAgentProviderOptions : AgentOptions
    {
        public static string ProviderSectionName { get; } = "Agents:InvalidAgenteProvider";

        public override AgentProvider Provider => (AgentProvider)int.MaxValue;
    }

    private sealed class FakeBackend(IReadOnlyCollection<AgentModelDescriptor> catalog) : IGitHubCopilotBackend
    {
        public AgentProvider Provider => AgentProvider.GitHubCopilot;

        public AgentModel Model => AgentModel.Auto;

        public bool Enabled => true;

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
