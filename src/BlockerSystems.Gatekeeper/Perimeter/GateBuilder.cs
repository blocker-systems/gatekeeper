using BlockerSystems.Gatekeeper.Configuration;
using BlockerSystems.Gatekeeper.Enums;
using BlockerSystems.Gatekeeper.Interfaces;
using BlockerSystems.Gatekeeper.Models;

namespace BlockerSystems.Gatekeeper.Perimeter;

public class GateBuilder : IGateBuilder
{
    private readonly List<Template> _routes = new();
    private readonly IGateConfiguration _configuration;

    private GateBuilder(IGateConfiguration configuration)
    {
        _configuration = configuration;
    }

    /// <summary>
    /// Creates a builder that defaults to granting all supported HTTP methods with prefix matching and no API version filter.
    /// </summary>
    /// <returns>A new builder with no rules or fallback configured.</returns>
    public static IGateBuilder CreateDefaultBuilder() => new GateBuilder(new DefaultConfiguration());

    /// <summary>
    /// Creates a builder with the supplied rule defaults.
    /// </summary>
    /// <param name="configuration">The defaults used for options omitted when adding rules.</param>
    /// <returns>A new builder with no rules or fallback configured.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configuration"/> is <see langword="null"/>.</exception>
    public static IGateBuilder CreateGateBuilder(IGateConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return new GateBuilder(configuration);
    }

    /// <summary>
    /// Creates a builder and lets the caller customize the rule defaults.
    /// </summary>
    /// <param name="configuration">A callback invoked once to customize a new default configuration before the builder is returned.</param>
    /// <returns>A new builder with no rules or fallback configured.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configuration"/> is <see langword="null"/>.</exception>
    public static IGateBuilder CreateGateBuilder(Action<IGateConfiguration> configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var config = new DefaultConfiguration();
        configuration(config);
        return new GateBuilder(config);
    }

    /// <inheritdoc/>
    public IGateBuilder Get(string path, Permission? permission = null, Algorithm? algorithm = null, string[]? versions = null)
        => Add(path, Method.Get, permission, algorithm, versions);

    /// <inheritdoc/>
    public IGateBuilder Post(string path, Permission? permission = null, Algorithm? algorithm = null, string[]? versions = null)
        => Add(path, Method.Post, permission, algorithm, versions);

    /// <inheritdoc/>
    public IGateBuilder Put(string path, Permission? permission = null, Algorithm? algorithm = null, string[]? versions = null)
        => Add(path, Method.Put, permission, algorithm, versions);

    /// <inheritdoc/>
    public IGateBuilder Delete(string path, Permission? permission = null, Algorithm? algorithm = null, string[]? versions = null)
        => Add(path, Method.Delete, permission, algorithm, versions);

    /// <inheritdoc/>
    public IGateBuilder Patch(string path, Permission? permission = null, Algorithm? algorithm = null, string[]? versions = null)
        => Add(path, Method.Patch, permission, algorithm, versions);

    /// <inheritdoc/>
    public IGateBuilder Grant(string path, Method? method = null, string[]? versions = null, Algorithm? algorithm = null)
        => Add(path, method, Permission.Grant, algorithm, versions);

    /// <inheritdoc/>
    public IGateBuilder Deny(string path, Method? method = null, string[]? versions = null, Algorithm? algorithm = null)
        => Add(path, method, Permission.Deny, algorithm, versions);

    /// <inheritdoc/>
    public IGateBuilder Add(string path, Method? method = null, Permission? permission = null,
        Algorithm? algorithm = null, string[]? versions = null)
    {
        _routes.Add(Template.Add(path,
            permission: permission ?? _configuration.Permission,
            method: method ?? _configuration.Method,
            algorithm: algorithm ?? _configuration.Algorithm,
            versions: versions ?? _configuration.Versions));

        return this;
    }

    /// <inheritdoc/>
    public IGateBuilder OtherwiseGrant() => SetFallback(Permission.Grant);

    /// <inheritdoc/>
    public IGateBuilder OtherwiseDeny() => SetFallback(Permission.Deny);

    /// <inheritdoc/>
    public IGateBuilder GrantAll() => OtherwiseGrant();

    /// <inheritdoc/>
    public IGateBuilder DenyAll() => OtherwiseDeny();

    private IGateBuilder SetFallback(Permission permission)
    {
        if (_routes.Exists(route => route.Path == Helpers.Path.WildCard))
            throw new InvalidOperationException("Only one fallback (OtherwiseGrant or OtherwiseDeny) can be configured.");

        _routes.Add(Template.WildCard(permission));
        return this;
    }

    /// <inheritdoc/>
    public IReadOnlyCollection<Template> Build() => Array.AsReadOnly(_routes.ToArray());
}
