namespace Starter.Bff.Authorization;

public static class BffAuthorizationExtensions
{
    public static IServiceCollection AddBffAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.AddPolicy("SignedIn", policy => policy.RequireAuthenticatedUser());
        });

        return services;
    }
}
