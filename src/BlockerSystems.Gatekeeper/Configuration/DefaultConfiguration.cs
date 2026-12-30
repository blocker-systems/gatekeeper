using BlockerSystems.Gatekeeper.Enums;
using BlockerSystems.Gatekeeper.Interfaces;

namespace BlockerSystems.Gatekeeper.Configuration;

public class DefaultConfiguration : IGateConfiguration
{
    /// <summary>
    /// Default configuration for Permission.
    /// </summary>
    public Permission Permission { get; set; } = Permission.Grant;

    /// <summary>
    /// Default configuration for Algorithm.
    /// </summary>
    public Algorithm Algorithm { get; set; } = Algorithm.StartsWith;

    /// <summary>
    /// Default configuration Method.
    /// </summary>
    public Method Method { get; set; } = Method.All;

    /// <summary>
    /// Default configuration versions.
    /// </summary>
    public string[]? Versions { get; set; } = null;
}
