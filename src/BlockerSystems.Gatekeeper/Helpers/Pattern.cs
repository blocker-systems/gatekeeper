namespace BlockerSystems.Gatekeeper.Helpers;

public class Pattern
{
    /// <summary>
    /// Matches a nonempty segment consisting entirely of ASCII letters.
    /// </summary>
    public const string Alpha = @"\A[a-zA-Z]+\z";

    /// <summary>
    /// Matches a nonempty segment consisting entirely of ASCII letters and digits.
    /// </summary>
    public const string Alphanumeric = @"\A[a-zA-Z0-9]+\z";

    /// <summary>
    /// Matches an ASCII alphanumeric segment with optional single hyphens between groups.
    /// </summary>
    public const string Slug = @"\A[a-zA-Z0-9]+(?:-[a-zA-Z0-9]+)*\z";

    /// <summary>
    /// Regex pattern that matches our base url with the version.
    /// </summary>
    public const string BasePath = @".*[vV]([0-9]+[.][0-9]+|[0-9]+)";

    /// <summary>
    /// Regex pattern that matches a Guid.
    /// </summary>
    public const string Guid = @"(?im)^[{(]?[0-9A-F]{8}[-]?(?:[0-9A-F]{4}[-]?){3}[0-9A-F]{12}[)}]?$";

    /// <summary>
    /// Regex pattern that matches an optional route variable.
    /// </summary>
    public const string Optional = @"^[{][A-Za-z0-9]+[\?][}]$";

    /// <summary>
    /// Regex pattern that checks if a route contains a optional variable.
    /// </summary>
    public const string HasOptional = @"[{][A-Za-z0-9]+[\?][}]";

    /// <summary>
    /// Regex pattern that matches a route variables that is not optional.
    /// </summary>
    public const string Variable = @"^[{][A-Za-z0-9]+[\?]?[}]$";

    /// <summary>
    /// Regex pattern that matches the route version segment.
    /// </summary>
    public const string Path = @".*[vV]([0-9]+[.][0-9]+|[0-9]+)";
}
