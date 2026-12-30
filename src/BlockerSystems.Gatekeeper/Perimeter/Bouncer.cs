using BlockerSystems.Gatekeeper.Enums;
using BlockerSystems.Gatekeeper.Helpers;
using BlockerSystems.Gatekeeper.Models;
using Microsoft.AspNetCore.Http;
using Path = BlockerSystems.Gatekeeper.Helpers.Path;

namespace BlockerSystems.Gatekeeper.Perimeter;

public class Bouncer
{
    /// <summary>
    /// Matching algorithm on HttpRequest.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="routes"></param>
    /// <returns></returns>
    public static bool IsAllowed(HttpRequest request, IEnumerable<Template> routes)
    {
        return IsAllowed(request.Path.Value ?? string.Empty, request.Method, routes);
    }

    /// <summary>
    /// Matching algorithm on string.
    /// </summary>
    /// <param name="requestPath"></param>
    /// <param name="requestMethod"></param>
    /// <param name="routes"></param>
    /// <returns></returns>
    public static bool IsAllowed(string requestPath, string requestMethod, IEnumerable<Template> routes)
    {
        var method = Template.GetMethod(requestMethod);
        if (method == Method.None || (requestPath.Length > 0 && requestPath[0] != '/'))
            return false;

        var (version, prefixLength) = Template.ParseVersionPrefix(requestPath);
        var path = requestPath.AsSpan(prefixLength);
        if (!path.IsEmpty)
            path = path[1..];
        if (path.Length > 1 && path[^1] == '/')
            path = path[..^1];

        string[] requestSegments = path.IsEmpty ? [] : path.ToString().Split('/');
        Permission? fallback = null;
        foreach (var route in routes)
        {
            if (!route.Method.HasFlag(method))
                continue;

            if (route.Path == Path.WildCard)
            {
                fallback ??= route.Permission;
                continue;
            }

            if (route.Versions is { Length: > 0 } versions && (version is null || !versions.Contains(version)))
                continue;

            if (IsMatch(route, requestSegments))
                return route.Permission == Permission.Grant;
        }

        return fallback == Permission.Grant;
    }

    /// <summary>
    /// Matches endpoint that contain the custom attribute of RouteMatchAttribute
    /// with the middleware class type in the generic type.
    /// </summary>
    /// <param name="context"></param>
    /// <typeparam name="TMiddleware"></typeparam>
    public static bool IsAllowed<TMiddleware>(HttpContext context) where TMiddleware : class
    {
        var httpMethod = Template.GetMethod(context.Request);
        var attribute = context.GetEndpoint()?.Metadata
            .GetMetadata<BouncerAttribute<TMiddleware>>();

        if (attribute is null || httpMethod == Method.None)
            return false;

        return attribute.Permission == Permission.Deny
            ? !attribute.Method.HasFlag(httpMethod)
            : attribute.Method.HasFlag(httpMethod);
    }

    private static bool IsMatch(Template template, string[] requestSegments)
    {
        var segments = template.Segments;
        if (template.Algorithm == Algorithm.Exact && requestSegments.Length > segments.Length)
            return false;

        var count = Math.Min(segments.Length, requestSegments.Length);
        if (count < segments.Length && !segments[count].Optional)
            return false;

        for (var i = 0; i < count; i++)
        {
            var segment = segments[i];
            var value = requestSegments[i];
            if (value.Length == 0)
                return false;

            var matches = segment.Constraint is { } constraint
                ? Validator.Validate(value, constraint)
                : Validator.IsMatch(segment.Value, value);
            if (!matches)
                return false;
        }

        return true;
    }
}
