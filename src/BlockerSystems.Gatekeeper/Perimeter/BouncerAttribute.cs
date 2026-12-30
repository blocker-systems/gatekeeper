using BlockerSystems.Gatekeeper.Enums;

namespace BlockerSystems.Gatekeeper.Perimeter;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class BouncerAttribute<TMiddleware> : Attribute
{
    /// <summary>
    /// Type of route matching.
    /// </summary>
    public Permission Permission { get; init; } = Permission.Grant;

    /// <summary>
    /// Methods to match
    /// </summary>
    public Method Method { get; init; } = Method.All;
}
