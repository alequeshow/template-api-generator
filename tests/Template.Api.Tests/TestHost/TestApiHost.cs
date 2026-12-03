using System.Linq.Expressions;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Template.Api.Extensions;
using Template.Api.Extensions.EndpointMappers;
using Template.Application.Handlers;
using Template.Application.Interfaces.Security;
using Template.Contract;
using Template.Contract.Authentication;
using Template.Model.Interfaces;
using Template.Model.Interfaces.Validators;
using Template.Model.ValueObjects;
using AppAuthenticationService = Template.Application.Interfaces.Security.IAuthenticationService;

namespace Template.Api.Tests.TestHost;

internal sealed class TestApiHost : IAsyncDisposable
{
    private TestApiHost(
        WebApplication app,
        HttpClient client,
        Mock<IUserRegistrationService> registrationService,
        Mock<AppAuthenticationService> authenticationService)
    {
        App = app;
        Client = client;
        RegistrationService = registrationService;
        AuthenticationService = authenticationService;
    }

    public WebApplication App { get; }
    public HttpClient Client { get; }
    public Mock<IUserRegistrationService> RegistrationService { get; }
    public Mock<AppAuthenticationService> AuthenticationService { get; }

    public static async Task<TestApiHost> CreateAsync(
        Action<Mock<IUserRegistrationService>, Mock<AppAuthenticationService>>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Testing"
        });
        builder.WebHost.UseTestServer();
        builder.Services.AddOpenApi();
        builder.Services.AddAuthentication("Test")
            .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>("Test", _ => { });
        builder.Services.AddAuthorization();

        var user = new Model.User
        {
            Id = "user-1",
            UserId = new UserIdentifier("ada"),
            Name = new PersonName("Ada", "Lovelace"),
            Email = new Email("ada@example.com"),
            ActiveInfo = new ActiveInfo()
        };
        var status = new Model.Status
        {
            Id = "status-1",
            Value = "online",
            Description = "availability",
            TimeStamp = DateTime.UtcNow
        };

        var userRepository = new Mock<IRepository<Model.User, string>>();
        userRepository.Setup(x => x.GetByIdAsync(It.IsAny<string>()))
            .ReturnsAsync((string id) => id == user.Id ? user : null!);
        userRepository.Setup(x => x.ListAsync(It.IsAny<Expression<Func<Model.User, bool>>>()))
            .ReturnsAsync(new[] { user }.AsEnumerable());
        userRepository.Setup(x => x.AddAsync(It.IsAny<Model.User>()))
            .ReturnsAsync((Model.User model) =>
            {
                model.Id = "user-created";
                return model;
            });
        builder.Services.AddSingleton(userRepository.Object);

        var statusRepository = new Mock<IRepository<Model.Status, string>>();
        statusRepository.Setup(x => x.GetByIdAsync(It.IsAny<string>()))
            .ReturnsAsync((string id) => id == status.Id ? status : null!);
        statusRepository.Setup(x => x.ListAsync(It.IsAny<Expression<Func<Model.Status, bool>>>()))
            .ReturnsAsync(new[] { status }.AsEnumerable());
        statusRepository.Setup(x => x.AddAsync(It.IsAny<Model.Status>()))
            .ReturnsAsync((Model.Status model) =>
            {
                model.Id = "status-created";
                return model;
            });
        builder.Services.AddSingleton(statusRepository.Object);

        var validator = new Mock<IUserValidator>();
        validator.Setup(x => x.ValidateForAddAsync(It.IsAny<Model.User>()))
            .ReturnsAsync((IEnumerable<Error>?)null);
        validator.Setup(x => x.ValidateForUpdateAsync(It.IsAny<Model.User>()))
            .ReturnsAsync((IEnumerable<Error>?)null);
        builder.Services.AddSingleton<IUserValidator>(validator.Object);

        builder.Services.AddScoped<UserQueryHandler>();
        builder.Services.AddScoped<UserCommandHandler>();
        builder.Services.AddScoped<StatusQueryHandler>();
        builder.Services.AddScoped<StatusCommandHandler>();

        var registrationService = new Mock<IUserRegistrationService>();
        registrationService.Setup(x => x.RegisterUserAsync(
                It.IsAny<UserRegistrationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserRegistrationResult
            {
                IsSuccessful = true,
                UserId = "user-1",
                Status = UserRegistrationStatus.Success,
                Message = "registered"
            });
        var authenticationService = new Mock<AppAuthenticationService>();
        authenticationService.Setup(x => x.GetTokenAsync(
                It.IsAny<UserCredentialsRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(TokenResult());
        authenticationService.Setup(x => x.RefreshTokenAsync(
                It.IsAny<RefreshTokenRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(TokenResult());
        authenticationService.Setup(x => x.GetUserInfoAsync(
                It.IsAny<Microsoft.AspNetCore.Http.HttpContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User
            {
                Id = user.Id,
                UserId = user.UserId.Identifier,
                FirstName = user.Name.FirstName,
                LastName = user.Name.LastName,
                Email = user.Email.Value,
                IsActive = true
            });
        configure?.Invoke(registrationService, authenticationService);
        builder.Services.AddSingleton<IUserRegistrationService>(registrationService.Object);
        builder.Services.AddSingleton<AppAuthenticationService>(authenticationService.Object);

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapEndpoints();
        await app.StartAsync();

        return new TestApiHost(app, app.GetTestClient(), registrationService, authenticationService);
    }

    public void AddTestIdentity()
    {
        Client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Test", "authenticated");
    }

    public ValueTask DisposeAsync()
    {
        Client.Dispose();
        return App.DisposeAsync();
    }

    private static TokenAuthenticationResult TokenResult() => new()
    {
        Token = "access-token",
        RefreshToken = "refresh-token",
        ExpiresAt = DateTime.UtcNow.AddMinutes(5),
        UserId = "user-1"
    };
}

internal sealed class TestAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.ContainsKey("Authorization"))
            return Task.FromResult(AuthenticateResult.NoResult());

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "user-1")],
            Scheme.Name);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
