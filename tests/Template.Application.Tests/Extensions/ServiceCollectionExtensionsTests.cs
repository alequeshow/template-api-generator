using Microsoft.Extensions.DependencyInjection;
using Template.Application.Extensions;
using Template.Application.Handlers;
using Template.Application.Interfaces.Security;
using Template.Model.Interfaces.Validators;

namespace Template.Application.Tests.Extensions;

public class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddApplicationServices_RegistersHandlersAndServices()
    {
        var services = new ServiceCollection();

        var result = services.AddApplicationServices();

        Assert.Same(services, result);
        Assert.Contains(services, x => x.ServiceType == typeof(UserQueryHandler));
        Assert.Contains(services, x => x.ServiceType == typeof(StatusCommandHandler));
        Assert.Contains(services, x => x.ServiceType == typeof(IUserValidator));
        Assert.Contains(services, x => x.ServiceType == typeof(IAuthenticationService));
        Assert.Contains(services, x => x.ServiceType == typeof(IUserRegistrationService));
    }
}
