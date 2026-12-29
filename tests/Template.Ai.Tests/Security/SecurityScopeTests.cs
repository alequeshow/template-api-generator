using System.Collections;
using System.Reflection;
using Template.Ai.Configuration;
using Template.Ai.Interfaces;
using Template.Ai.Providers.GitHubCopilot;

namespace Template.Ai.Tests.Security;

public class SecurityScopeTests
{
    [Fact]
    public void PublicAgentApi_DoesNotExposeProviderSdkTypes()
    {
        var assembly = typeof(IAgent<,>).Assembly;
        var exposedTypes = assembly.GetExportedTypes();
        var publicMethods = exposedTypes.SelectMany(type =>
            type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static));
        var signatureTypes = publicMethods
            .SelectMany(method => method.GetParameters().Select(parameter => parameter.ParameterType)
                .Append(method.ReturnType));

        Assert.DoesNotContain(signatureTypes, type =>
            type.Assembly.GetName().Name?.StartsWith("GitHub.Copilot", StringComparison.Ordinal) == true
            || type.Assembly.GetName().Name?.StartsWith("Microsoft.Agents.AI", StringComparison.Ordinal) == true);
    }

    [Fact]
    public void CopilotSessionConfiguration_DisablesToolsAndCapabilities()
    {
        var config = CreateSessionConfig("auto");
        var configType = config.GetType();

        Assert.True(IsEmpty(configType.GetProperty("Tools")!.GetValue(config)));
        Assert.True(IsEmpty(configType.GetProperty("AvailableTools")!.GetValue(config)));
        Assert.True(IsEmpty(configType.GetProperty("McpServers")!.GetValue(config)));
        Assert.Equal(false, configType.GetProperty("EnableFileHooks")!.GetValue(config));
        Assert.Equal(false, configType.GetProperty("EnableConfigDiscovery")!.GetValue(config));
    }

    [Fact]
    public void AgentOptions_ContainNoCredentialOrRequestContentFields()
    {
        var propertyNames = typeof(AgentOptions).GetProperties().Select(property => property.Name);

        Assert.Equal(
            new[] { "Enabled", "Provider", "Model", "ProviderSectionName" }.Order(),
            propertyNames.Order());
    }

    private static bool IsEmpty(object? value) =>
        value is null || value is IEnumerable enumerable && !enumerable.Cast<object?>().Any();

    private static object CreateSessionConfig(string modelId)
    {
        var backendType = typeof(IGitHubCopilotBackend).Assembly.GetType(
            "Template.Ai.Providers.GitHubCopilot.GitHubCopilotBackend",
            throwOnError: true)!;
        var builder = backendType.GetMethod("BuildSessionConfig", BindingFlags.NonPublic | BindingFlags.Static)!;

        return builder.Invoke(null, [modelId])!;
    }
}
