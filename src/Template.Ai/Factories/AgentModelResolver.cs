using Template.Model.Agent;

namespace Template.Ai.Factories;

internal sealed record AgentModelDescriptor(string Id, string Name);

internal static class AgentModelResolver
{
    public static string Resolve(AgentModel model, IReadOnlyCollection<AgentModelDescriptor> catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        if (!Enum.IsDefined(model))
        {
            throw new NotSupportedException("The configured agent model is not supported.");
        }

        if (model == AgentModel.Auto)
        {
            var autoModels = catalog
                .Where(item => string.Equals(item.Id, "auto", StringComparison.OrdinalIgnoreCase))
                .ToArray();

            return autoModels.Length switch
            {
                1 => autoModels[0].Id,
                0 => throw new NotSupportedException("Automatic model selection is not available for this account."),
                _ => throw new InvalidOperationException("Automatic model selection could not be resolved unambiguously.")
            };
        }

        var displayName = model switch
        {
            AgentModel.MaiCode2 => "MAI Code 2",
            AgentModel.ClaudeSonnet56 => "Claude Sonnet 5.6",
            AgentModel.GeminiHelium => "Gemini Helium",
            AgentModel.Gpt61Terra => "GPT-6.1 Terra",
            _ => throw new NotSupportedException("The configured agent model is not supported.")
        };

        var matchingModels = catalog
            .Where(item => string.Equals(item.Name, displayName, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        return matchingModels.Length switch
        {
            1 when !string.IsNullOrWhiteSpace(matchingModels[0].Id) => matchingModels[0].Id,
            0 => throw new NotSupportedException("The configured agent model is not available for this account."),
            _ => throw new InvalidOperationException("The configured agent model could not be resolved unambiguously.")
        };
    }
}
