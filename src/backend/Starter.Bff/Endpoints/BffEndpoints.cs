using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Antiforgery;

namespace Starter.Bff.Endpoints;

public static class BffEndpoints
{
    public static IEndpointRouteBuilder MapBffEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/bff/antiforgery", (HttpContext context, IAntiforgery antiforgery) =>
        {
            var tokens = antiforgery.GetAndStoreTokens(context);
            return Results.Ok(new { requestToken = tokens.RequestToken });
        }).RequireAuthorization("SignedIn");

        endpoints.MapGet("/bff/user", (HttpContext context) =>
        {
            var user = context.User;
            return Results.Ok(new
            {
                isAuthenticated = user.Identity?.IsAuthenticated ?? false,
                name = user.Identity?.Name,
                claims = user.Claims
                    .Where(claim => claim.Type is "name" or "preferred_username" or "oid" or "roles")
                    .Select(claim => new { claim.Type, claim.Value })
            });
        }).RequireAuthorization("SignedIn");

        endpoints.MapGet("/bff/login", (string? returnUrl) =>
        {
            var destination = LocalRedirectPath(returnUrl);
            return Results.Challenge(
                new AuthenticationProperties { RedirectUri = destination },
                [OpenIdConnectDefaults.AuthenticationScheme]);
        }).AllowAnonymous();

        endpoints.MapPost("/bff/logout", async (HttpContext context) =>
        {
            if (context.Features.Get<IAntiforgeryValidationFeature>()?.IsValid != true)
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            await context.SignOutAsync(
                OpenIdConnectDefaults.AuthenticationScheme,
                new AuthenticationProperties { RedirectUri = "/" });
        }).RequireAuthorization("SignedIn")
            .WithMetadata(new RequireAntiforgeryTokenAttribute(true));

        return endpoints;
    }

    internal static string LocalRedirectPath(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && value.StartsWith("/", StringComparison.Ordinal)
        && !value.StartsWith("//", StringComparison.Ordinal)
        && !value.Contains('\\')
            ? value
            : "/";
}
