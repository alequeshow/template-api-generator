using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Template.Ai.Factories;
using Template.Api.Configuration;
using Template.Api.Extensions;

namespace Template.Api.Tests.Handlers;

public class ServiceCollectionExtensionsTests
{
    [Fact]
    public void ConfigureServices_RegistersApplicationServicesAndMongoOptions()
    {
        var services = new ServiceCollection();
        services.Configure<AppConfiguration>(_ => { });

        var result = services.ConfigureServices(new ConfigurationBuilder().Build());

        Assert.Same(services, result);
        Assert.Contains(services, x => x.ServiceType == typeof(Template.Application.Handlers.UserQueryHandler));
        Assert.Contains(services, x => x.ServiceType == typeof(Template.Model.Interfaces.IRepository<Template.Model.User, string>));
        Assert.DoesNotContain(services, x => x.ServiceType == typeof(AgentFactory));
    }

    [Fact]
    public void ConfigureAuthentication_RegistersJwtBearerAndAuthorization()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Authorization:JwtSettings:Secret"] = "test-signing-key-that-is-at-least-thirty-two-bytes-long",
                ["Authorization:JwtSettings:Issuer"] = "issuer",
                ["Authorization:JwtSettings:Audience"] = "audience"
            })
            .Build();

        services.ConfigureAuthentication(configuration);
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);

        Assert.Equal("issuer", options.TokenValidationParameters.ValidIssuer);
        Assert.Equal("audience", options.TokenValidationParameters.ValidAudience);
    }

    [Fact]
    public void ConfigureAuthentication_WithoutJwtConfiguration_Throws()
    {
        var services = new ServiceCollection();

        Assert.Throws<InvalidOperationException>(() =>
            services.ConfigureAuthentication(new ConfigurationBuilder().Build()));
    }

    [Fact]
    public void ConfigureSwagger_AddsSwaggerServices()
    {
        var services = new ServiceCollection();

        var result = services.ConfigureSwagger();

        Assert.Same(services, result);
        Assert.NotEmpty(services);
    }
}
