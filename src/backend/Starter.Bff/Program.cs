using Microsoft.AspNetCore.HttpOverrides;
using Starter.Bff.Authentication;
using Starter.Bff.Authorization;
using Starter.Bff.Endpoints;
using Starter.Bff.Proxy;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddBffAuthentication(builder.Configuration);
builder.Services.AddBffAuthorization();
builder.Services.AddBffReverseProxy(builder.Configuration);

// Trust forwarded headers only from explicitly configured proxies in production.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
    app.UseHsts();
}
app.UseForwardedHeaders();
app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapHealthChecks("/health/live").AllowAnonymous();
app.MapBffEndpoints();

// Proxy is authenticated at the gateway boundary. Add per-route authorization policies
// and downstream token forwarding before connecting production APIs.
app.MapBffReverseProxy();
app.MapFallbackToFile("index.html");
app.Run();

public partial class Program;
