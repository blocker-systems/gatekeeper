using System.Text.RegularExpressions;
using BlockerSystems.Gatekeeper.Enums;
using BlockerSystems.Gatekeeper.Helpers;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Ex = System.Text.RegularExpressions.Regex;

namespace BlockerSystems.Gatekeeper.Models;

public record Template
{
    private const string VersionNumber = @"[0-9]+(?:\.[0-9]+)?";
    private static readonly Regex VersionPrefix = new($@"\A/api/v({VersionNumber})(?=/|\z)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex RuleVersion = new($@"\A[vV]?({VersionNumber})\z");

    internal readonly record struct RouteSegment(string Value, string? Constraint = null, bool Optional = false);
    internal RouteSegment[] Segments { get; private init; } = [];

    /// <summary>
    /// Url that will be matched against.
    /// </summary>
    public string Path { get; private init; }

    /// <summary>
    /// Match either the start of a route or the exact string.
    /// </summary>
    public Algorithm Algorithm { get; private init; }

    /// <summary>
    /// Match type to include or exclude the Template.
    /// </summary>
    public Permission Permission { get; private init; }

    /// <summary>
    /// The supported HTTP methods selected by this rule.
    /// </summary>
    public Method Method { get; private init; }

    /// <summary>
    /// Route versions to be matched. If versions is null or empty,
    /// the rule can match both versioned and unversioned requests.
    /// </summary>
    public string[]? Versions { get; private init; }

    /// <summary>
    /// Adds a route that matches the GET method type.
    /// </summary>
    /// <param name="path">The route path to match.</param>
    /// <param name="permission"></param>
    /// <param name="algorithm"></param>
    /// <param name="versions">The versions the path should match against.</param>
    /// <returns></returns>
    internal static Template Get(string path
        , Permission permission = Permission.Grant
        , Algorithm algorithm = Algorithm.StartsWith
        , string[]? versions = null)
    {
        return Add(path, permission, versions, Method.Get, algorithm);
    }

    /// <summary>
    /// Adds a route that matches the POST method type.
    /// </summary>
    /// <param name="path"></param>
    /// <param name="permission"></param>
    /// <param name="algorithm"></param>
    /// <param name="versions"></param>
    /// <returns></returns>
    internal static Template Post(string path
        , Permission permission = Permission.Grant
        , Algorithm algorithm = Algorithm.StartsWith
        , string[]? versions = null)
    {
        return Add(path, permission, versions, Method.Post, algorithm);
    }

    /// <summary>
    /// Adds a route that matches the PUT method type.
    /// </summary>
    /// <param name="path"></param>
    /// <param name="permission"></param>
    /// <param name="algorithm"></param>
    /// <param name="versions"></param>
    /// <returns></returns>
    internal static Template Put(string path
        , Permission permission = Permission.Grant
        , Algorithm algorithm = Algorithm.StartsWith
        , string[]? versions = null)
    {
        return Add(path, permission, versions, Method.Put, algorithm);
    }

    /// <summary>
    /// Adds a route that matches the DELETE method type.
    /// </summary>
    /// <param name="path"></param>
    /// <param name="permission"></param>
    /// <param name="algorithm"></param>
    /// <param name="versions"></param>
    /// <returns></returns>
    internal static Template Delete(string path
        , Permission permission = Permission.Grant
        , Algorithm algorithm = Algorithm.StartsWith
        , string[]? versions = null)
    {
        return Add(path, permission, versions, Method.Delete, algorithm);
    }

    /// <summary>
    /// Adds a route that matches the PATCH method type.
    /// </summary>
    /// <param name="path"></param>
    /// <param name="permission"></param>
    /// <param name="algorithm"></param>
    /// <param name="versions"></param>
    /// <returns></returns>
    internal static Template Patch(string path
        , Permission permission = Permission.Grant
        , Algorithm algorithm = Algorithm.StartsWith
        , string[]? versions = null)
    {
        return Add(path, permission, versions, Method.Patch, algorithm);
    }

    /// <summary>
    /// Adds a route that matches all supported method types.
    /// </summary>
    /// <param name="path"></param>
    /// <param name="method"></param>
    /// <param name="algorithm"></param>
    /// <param name="versions"></param>
    /// <returns></returns>
    internal static Template Grant(string path
        , Method method = Method.All
        , Algorithm algorithm = Algorithm.StartsWith
        , string[]? versions = null)
    {
        return Add(path, Permission.Grant, versions, method, algorithm);
    }

    /// <summary>
    /// Adds a excluded route.
    /// </summary>
    /// <param name="path"></param>
    /// <param name="method"></param>
    /// <param name="algorithm"></param>
    /// <param name="versions"></param>
    /// <returns></returns>
    internal static Template Deny(string path
        , Method method = Method.All
        , Algorithm algorithm = Algorithm.StartsWith
        , string[]? versions = null)
    {
        return Add(path, Permission.Deny, versions, method, algorithm);
    }

    /// <summary>
    /// Match any path. Use this when using a bunch of exclude match times.
    /// If all the excludes pass then this will match anything left.
    /// </summary>
    /// <param name="permission"></param>
    /// <returns></returns>
    internal static Template WildCard(Permission permission = Permission.Grant)
    {
        return new Template { Path = Helpers.Path.WildCard, Permission = permission, Method = Method.All };
    }

    /// <summary>
    /// Adds routes.
    /// </summary>
    /// <param name="path"></param>
    /// <param name="permission"></param>
    /// <param name="versions"></param>
    /// <param name="method"></param>
    /// <param name="algorithm"></param>
    /// <returns></returns>
    internal static Template Add(string path
        , Permission permission = Permission.Grant
        , string[]? versions = null
        , Method method = Method.All
        , Algorithm algorithm = Algorithm.StartsWith)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (path == Helpers.Path.WildCard)
            throw new ArgumentException("Use OtherwiseGrant or OtherwiseDeny to add a fallback rule.", nameof(path));
        if (!Enum.IsDefined(permission))
            throw new ArgumentOutOfRangeException(nameof(permission));
        if (!Enum.IsDefined(algorithm))
            throw new ArgumentOutOfRangeException(nameof(algorithm));
        if ((method & ~Method.All) != 0)
            throw new ArgumentOutOfRangeException(nameof(method));

        var normalizedPath = path.StartsWith('/') ? path : $"/{path}";
        var (_, prefixLength) = ParseVersionPrefix(normalizedPath);
        var segments = normalizedPath[prefixLength..].Split('/', StringSplitOptions.RemoveEmptyEntries);

        return new Template
        {
            Path = $"/{string.Join('/', segments)}",
            Segments = ParseSegments(path, segments),
            Method = method,
            Versions = versions?.Select(NormalizeVersion).ToArray(),
            Permission = permission,
            Algorithm = algorithm
        };
    }

    private static RouteSegment[] ParseSegments(string path, string[] segments)
    {
        var parsed = new RouteSegment[segments.Length];
        var optionalSeen = false;
        for (var i = 0; i < segments.Length; i++)
        {
            var segment = segments[i];
            var optional = false;
            string? constraint = null;
            if (Ex.IsMatch(segment, Pattern.Variable))
            {
                optional = Ex.IsMatch(segment, Pattern.Optional);
                constraint = (optional ? segment[1..^2] : segment[1..^1]).ToLowerInvariant();
                if (!Validator.IsSupportedConstraint(constraint))
                    throw new ArgumentException($"Unsupported constraint '{constraint}' in rule '{path}'.", nameof(path));
            }
            else if (segment.Contains('{') || segment.Contains('}'))
            {
                throw new ArgumentException($"Malformed placeholder '{segment}' in rule '{path}'.", nameof(path));
            }

            if (optionalSeen && !optional)
                throw new ArgumentException($"Optional segments must come last in rule '{path}'.", nameof(path));

            parsed[i] = new RouteSegment(segment, constraint, optional);
            optionalSeen |= optional;
        }

        return parsed;
    }

    private static string NormalizeVersion(string version)
    {
        var match = version is null ? Match.Empty : RuleVersion.Match(version);
        if (!match.Success)
            throw new ArgumentException($"Invalid route version '{version}'. Use a version such as '1' or '1.2'.", "versions");

        return match.Groups[1].Value;
    }

    /// <summary>
    /// Converts an HttpRequest method to a Method enum.
    /// </summary>
    /// <param name="request"></param>
    /// <returns></returns>
    internal static Method GetMethod(HttpRequest request)
    {
        var method = GetMethod(request.Method);
        return method;
    }

    /// <summary>
    /// Converts an HttpRequest method to a Method enum.
    /// </summary>
    /// <param name="method"></param>
    /// <returns></returns>
    internal static Method GetMethod(string method)
    {
        if (HttpMethods.IsGet(method)) return Method.Get;
        if (HttpMethods.IsPost(method)) return Method.Post;
        if (HttpMethods.IsPut(method)) return Method.Put;
        if (HttpMethods.IsDelete(method)) return Method.Delete;
        if (HttpMethods.IsPatch(method)) return Method.Patch;
        if (HttpMethods.IsHead(method)) return Method.Head;
        return Method.None;
    }

    /// <summary>
    /// Identify a leading /api/v{version} prefix at a path segment boundary.
    /// </summary>
    internal static (string? Version, int PrefixLength) ParseVersionPrefix(string path)
    {
        var match = VersionPrefix.Match(path);
        return match.Success ? (match.Groups[1].Value, match.Length) : (null, 0);
    }

    /// <summary>
    /// Display object as string.
    /// </summary>
    /// <returns></returns>
    public override string ToString()
    {
        return JsonConvert.SerializeObject(this
            , Formatting.Indented
            , new StringEnumConverter());
    }
}
