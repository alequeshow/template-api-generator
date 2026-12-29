using Template.Ai.Interfaces;

namespace Template.Ai.Tests.Interfaces;

public class AgentContractTests
{
    [Fact]
    public void AgentContract_ConstrainsBothArgumentsToReferenceTypes()
    {
        var typeArguments = typeof(IAgent<,>).GetGenericArguments();

        Assert.All(typeArguments, typeArgument =>
            Assert.True(typeArgument.GenericParameterAttributes.HasFlag(
                System.Reflection.GenericParameterAttributes.ReferenceTypeConstraint)));
    }
}
