using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Starter.Bff.Endpoints;
using Xunit;

namespace Starter.Bff.Tests;

public sealed class BffEndpointTests(BffApplicationFactory factory)
    : IClassFixture<BffApplicationFactory>
{
    [Fact]
    public async Task UserEndpoint_RejectsAnonymousRequests()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/bff/user");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UserEndpoint_ReturnsAuthenticatedSession()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/bff/user");
        request.Headers.Add(TestAuthenticationHandler.AuthenticationHeader, "true");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ProxyRoute_RejectsAnonymousRequests()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/sample/test");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_RejectsRequestsWithoutAntiforgeryToken()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/bff/logout");
        request.Headers.Add(TestAuthenticationHandler.AuthenticationHeader, "true");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ProxyRoute_ForwardsAuthenticatedRequestsToConfiguredDestination()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/sample/test");
        request.Headers.Add(TestAuthenticationHandler.AuthenticationHeader, "true");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
    }

    [Theory]
    [InlineData("https://attacker.example", "/")]
    [InlineData("//attacker.example", "/")]
    [InlineData("/\\attacker.example", "/")]
    [InlineData("/dashboard", "/dashboard")]
    public void LoginReturnUrl_IsRestrictedToLocalPaths(string? returnUrl, string expected)
    {
        Assert.Equal(expected, BffEndpoints.LocalRedirectPath(returnUrl));
    }
}

public sealed class BffApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AzureAd:ClientId"] = "00000000-0000-0000-0000-000000000001",
                ["AzureAd:Instance"] = "https://login.microsoftonline.com/",
                ["AzureAd:TenantId"] = "common",
                ["ReverseProxy:Clusters:sample-api:Destinations:sample-api-destination:Address"] =
                    "http://127.0.0.1:1/"
            });
        });
        builder.ConfigureTestServices(services =>
        {
            services.AddAuthentication(TestAuthenticationHandler.TestScheme)
                .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                    TestAuthenticationHandler.TestScheme,
                    _ => { });
            services.AddAuthorization(options =>
                options.AddPolicy("SignedIn", policy => policy
                    .AddAuthenticationSchemes(TestAuthenticationHandler.TestScheme)
                    .RequireAuthenticatedUser()));
            services.Configure<AntiforgeryOptions>(options =>
                options.Cookie.SecurePolicy = CookieSecurePolicy.None);
        });
    }
}

public sealed class TestAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string TestScheme = "Test";
    public const string AuthenticationHeader = "X-Test-Authenticated";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.ContainsKey(AuthenticationHeader))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, "test-user")],
            TestScheme);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, TestScheme);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
