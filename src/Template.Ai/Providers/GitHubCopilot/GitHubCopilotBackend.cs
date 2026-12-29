using GitHub.Copilot;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Template.Ai.Factories;
using Template.Ai.Configuration;
using Template.Model.Agent;

namespace Template.Ai.Providers.GitHubCopilot;

internal sealed class GitHubCopilotBackend : IGitHubCopilotBackend, IAsyncDisposable
{
    private readonly ILogger<GitHubCopilotBackend> _logger;
    private readonly string _baseDirectory;
    private readonly CopilotClientOptions _clientOptions;
    private readonly CopilotClient _client;
    private readonly SemaphoreSlim _startLock = new(1, 1);
    private bool _started;

    public GitHubCopilotBackend(
        ILogger<GitHubCopilotBackend> logger,
        IOptions<GitHubCopilotAgentOptions> options)
    {
        _logger = logger;
        Options = options.Value;
        Enabled = Options.Enabled;
        Provider = Options.Provider;
        Model = Options.Model;
        _baseDirectory = CreateBaseDirectory();
        _clientOptions = new CopilotClientOptions
        {
            Mode = CopilotClientMode.Empty,
            BaseDirectory = _baseDirectory,
            GitHubToken = Options.AuthorizationToken
        };
        _client = new CopilotClient(_clientOptions);
    }

    private GitHubCopilotAgentOptions Options { get; }

    public AgentProvider Provider { get; }

    public AgentModel Model { get; }

    public bool Enabled { get; }

    public async Task<IReadOnlyCollection<AgentModelDescriptor>> ListModelsAsync(
        CancellationToken cancellationToken)
    {
        await EnsureStartedAsync(cancellationToken);

        var models = await _client.ListModelsAsync(cancellationToken);
        return models
            .Select(model => new AgentModelDescriptor(model.Id, model.Name))
            .ToArray();
    }

    public async Task<string> RunAsync(
        string prompt,
        string modelId,
        CancellationToken cancellationToken)
    {
        try
        {
            await EnsureStartedAsync(cancellationToken);
            var sessionConfig = BuildSessionConfig(modelId);
            var agent = _client.AsAIAgent(sessionConfig);
            var response = await agent.RunAsync(prompt, cancellationToken: cancellationToken);
            return response.Text;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            _logger.LogWarning("GitHub Copilot execution failed for configured model {ModelId}.", modelId);
            throw new AgentExecutionException("The GitHub Copilot agent execution failed.");
        }
    }

    private static SessionConfig BuildSessionConfig(string modelId)
    {
        var sessionConfig = new SessionConfig
        {
            Model = modelId,
            Tools = [],
            AvailableTools = [],
            McpServers = new Dictionary<string, McpServerConfig>(),
            EnableFileHooks = false,
            EnableConfigDiscovery = false
        };        

        return sessionConfig;
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await _client.DisposeAsync();
        }
        finally
        {
            _startLock.Dispose();
            if (Directory.Exists(_baseDirectory))
            {
                Directory.Delete(_baseDirectory, recursive: true);
            }
        }
    }

    private static string CreateBaseDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "template-api-generator", "copilot", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private async Task EnsureStartedAsync(CancellationToken cancellationToken)
    {
        if (_started)
        {
            return;
        }

        await _startLock.WaitAsync(cancellationToken);
        try
        {
            if (!_started)
            {
                await _client.StartAsync(cancellationToken);
                _started = true;
            }
        }
        finally
        {
            _startLock.Release();
        }
    }
}
