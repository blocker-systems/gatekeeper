using BlockerSystems.Gatekeeper.Enums;
using BlockerSystems.Gatekeeper.Perimeter;
using BlockerSystems.Gatekeeper.Tests.Integration.Fixtures;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

[assembly: AssemblyFixture(typeof(ApiFixture))]

namespace BlockerSystems.Gatekeeper.Tests.Integration.Fixtures;

public sealed class ApiFixture : IAsyncLifetime
{
    public const string AttributeHeader = "X-Test-Attribute-Branch";
    public const string RouteHeader = "X-Test-Route-Branch";

    private WebApplication? _app;
    private HttpClient? _client;

    public HttpClient Client => _client ?? throw new InvalidOperationException("The test host has not started.");

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddControllers().AddApplicationPart(typeof(MiddlewareController).Assembly);

        var app = builder.Build();
        _app = app;
        var rules = GateBuilder.CreateDefaultBuilder()
            .Deny("rules/orders/13", method: Method.Get, algorithm: Algorithm.Exact)
            .Get("rules/orders/{int}", algorithm: Algorithm.Exact)
            .Build();

        app.UsePathBase("/mounted");
        app.UseRouting();
        app.UseWhen(Bouncer.IsAllowed<MarkerMiddleware>,
            branch => branch.UseMiddleware<MarkerMiddleware>(AttributeHeader));
        app.UseWhen(context => Bouncer.IsAllowed(context.Request, rules),
            branch => branch.UseMiddleware<MarkerMiddleware>(RouteHeader));

        app.MapGet("/minimal/marked", () => Results.Ok())
            .WithMetadata(new BouncerAttribute<MarkerMiddleware>());
        app.MapGet("/minimal/unmarked", () => Results.Ok());

        string[] methods = [HttpMethods.Get, HttpMethods.Post];
        app.MapMethods("/minimal/ordered-metadata", methods, () => Results.Ok())
            .WithMetadata(
                new BouncerAttribute<MarkerMiddleware> { Method = Method.Get },
                new BouncerAttribute<MarkerMiddleware> { Method = Method.Post });

        app.MapMethods("/rules/orders/{id:int}", methods, () => Results.Ok());
        app.MapMethods("/api/v1/rules/orders/{id:int}", methods, () => Results.Ok());
        app.MapControllers();

        await app.StartAsync();
        _client = app.GetTestClient();
    }

    public async ValueTask DisposeAsync()
    {
        _client?.Dispose();
        if (_app is not null)
            await _app.DisposeAsync();
    }
}

public sealed class MarkerMiddleware(RequestDelegate next, string headerName)
{
    public Task InvokeAsync(HttpContext context)
    {
        context.Response.Headers[headerName] = "true";
        return next(context);
    }
}
