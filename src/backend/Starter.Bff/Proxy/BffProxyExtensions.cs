namespace Starter.Bff.Proxy;

public static class BffProxyExtensions
{
    public static IServiceCollection AddBffReverseProxy(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddReverseProxy()
            .LoadFromConfig(configuration.GetSection("ReverseProxy"));

        return services;
    }

    public static IEndpointRouteBuilder MapBffReverseProxy(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapReverseProxy().RequireAuthorization("SignedIn");
        return endpoints;
    }
}
