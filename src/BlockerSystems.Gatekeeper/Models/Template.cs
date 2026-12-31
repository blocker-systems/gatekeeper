using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using BlockerSystems.Gatekeeper.Enums;
using BlockerSystems.Gatekeeper.Helpers;
using Microsoft.AspNetCore.Http;
using Ex = System.Text.RegularExpressions.Regex;

namespace BlockerSystems.Gatekeeper.Models;

public record Template
{
    private const string VersionNumber = @"[0-9]+(?:\.[0-9]+)?";
    private static readonly Regex VersionPrefix = new($@"\A/api/v({VersionNumber})(?=/|\z)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex RuleVersion = new($@"\A[vV]?({VersionNumber})\z");
    private static readonly JsonSerializerOptions DisplayJsonOptions = new()
    {
        WriteIndented = true,
        NewLine = Environment.NewLine,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };
    private readonly string[]? _versions;

    internal readonly record struct RouteSegment(string Value, string? Constraint = null, bool Optional = false);
    internal RouteSegment[] Segments { get; private init; } = [];

    /// <summary>
    /// Url that will be matched against.
    /// </summary>
    public string Path { get; private init; } = string.Empty;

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
    /// A copy of the route versions to be matched. If versions is null or empty,
    /// the rule can match both versioned and unversioned requests.
    /// </summary>
    public string[]? Versions
    {
        get => _versions?.ToArray();
        private init => _versions = value;
    }

    internal bool MatchesVersion(string? version) =>
        _versions is not { Length: > 0 } || (version is not null && Array.IndexOf(_versions, version) >= 0);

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

        if (path.Contains("//", StringComparison.Ordinal))
            throw new ArgumentException("Route paths cannot contain empty segments.", nameof(path));

        var normalizedPath = path.StartsWith('/') ? path : $"/{path}";
        if (ParseVersionPrefix(normalizedPath).PrefixLength != 0)
            throw new ArgumentException("Omit the /api/v{version} prefix from rule paths. Use the versions argument to filter by version.", nameof(path));

        var segments = normalizedPath.Split('/', StringSplitOptions.RemoveEmptyEntries);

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
    public override string ToString() => JsonSerializer.Serialize(this, GetType(), DisplayJsonOptions);
}
