using BlockerSystems.Gatekeeper.Enums;

namespace BlockerSystems.Gatekeeper.Interfaces;

public interface IGateConfiguration
{
    /// <summary>
    /// Default configuration for Template.
    /// </summary>
    public Permission Permission { get; set; }

    /// <summary>
    /// Default configuration for Algorithm.
    /// </summary>
    public Algorithm Algorithm { get; set; }

    /// <summary>
    /// Default configuration RouteMethod.
    /// </summary>
    Method Method { get; set; }

    /// <summary>
    /// Default configuration versions.
    /// </summary>
    string[]? Versions { get; set; }
}
