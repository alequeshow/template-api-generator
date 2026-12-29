using Template.Ai.Factories;
using Template.Model.Agent;

namespace Template.Ai.Tests.Factories;

public class AgentModelResolverTests
{
    [Fact]
    public void Resolve_Auto_UsesProviderNativeAutoId()
    {
        var catalog = new[]
        {
            new AgentModelDescriptor("auto", "Automatic"),
            new AgentModelDescriptor("model-a", "Model A")
        };

        var result = AgentModelResolver.Resolve(AgentModel.Auto, catalog);

        Assert.Equal("auto", result);
    }

    [Theory]
    [InlineData(AgentModel.MaiCode2, "MAI Code 2", "mai-code-2")]
    [InlineData(AgentModel.ClaudeSonnet56, "Claude Sonnet 5.6", "claude-sonnet-5.6")]
    [InlineData(AgentModel.GeminiHelium, "Gemini Helium", "gemini-helium")]
    [InlineData(AgentModel.Gpt61Terra, "GPT-6.1 Terra", "gpt-6.1-terra")]
    public void Resolve_NamedModel_UsesExactCatalogId(AgentModel model, string name, string id)
    {
        var result = AgentModelResolver.Resolve(model, [new AgentModelDescriptor(id, name)]);

        Assert.Equal(id, result);
    }

    [Fact]
    public void Resolve_UnavailableModel_RejectsWithoutFallback()
    {
        var exception = Assert.Throws<NotSupportedException>(() =>
            AgentModelResolver.Resolve(AgentModel.MaiCode2, [new AgentModelDescriptor("auto", "Automatic")]));

        Assert.Contains("not available", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Resolve_AmbiguousName_Rejects()
    {
        var catalog = new[]
        {
            new AgentModelDescriptor("id-1", "MAI Code 2"),
            new AgentModelDescriptor("id-2", "MAI Code 2")
        };

        Assert.Throws<InvalidOperationException>(() => AgentModelResolver.Resolve(AgentModel.MaiCode2, catalog));
    }

    [Fact]
    public void Resolve_UnknownEnumValue_Rejects()
    {
        Assert.Throws<NotSupportedException>(() =>
            AgentModelResolver.Resolve((AgentModel)int.MaxValue, []));
    }
}
