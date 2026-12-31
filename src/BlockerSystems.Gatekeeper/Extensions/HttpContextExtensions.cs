using Microsoft.AspNetCore.Http;

namespace BlockerSystems.Gatekeeper.Extensions;

/// <summary>
/// Compatibility helpers for explicitly qualified calls. Use ASP.NET Core's extension methods for instance syntax.
/// </summary>
public static class HttpContextExtensions
{
    /// <summary>
    /// Gets the endpoint for the current request.
    /// </summary>
    public static Endpoint? GetEndpoint(HttpContext context) =>
        EndpointHttpContextExtensions.GetEndpoint(context);

    /// <summary>
    /// Sets the endpoint for the current request.
    /// </summary>
    public static void SetEndpoint(HttpContext context, Endpoint? endpoint) =>
        EndpointHttpContextExtensions.SetEndpoint(context, endpoint);
}
