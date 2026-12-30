using BlockerSystems.Gatekeeper.Enums;
using BlockerSystems.Gatekeeper.Models;

namespace BlockerSystems.Gatekeeper.Interfaces;

/// <summary>
/// Builds an ordered set of rules that select requests for a middleware branch.
/// </summary>
/// <remarks>
/// The first matching specific rule wins. If none matches, the fallback is used; without one,
/// the request skips the branch. Calling <see cref="Build"/> does not close the builder.
/// </remarks>
public interface IGateBuilder
{
    /// <summary>Adds a rule for GET requests.</summary>
    /// <param name="path">The route template without the API version prefix, for example <c>orders/{int}</c>.</param>
    /// <param name="permission">Whether a match enters or skips the branch. <see langword="null"/> uses the configured permission.</param>
    /// <param name="algorithm">Whether to match the complete path or a prefix of whole segments. <see langword="null"/> uses the configured algorithm.</param>
    /// <param name="versions">The allowed API versions, such as <c>1</c> or <c>1.2</c>. <see langword="null"/> inherits the configured filter; an empty array removes the filter.</param>
    /// <returns>The current builder, for chaining.</returns>
    IGateBuilder Get(string path, Permission? permission = null, Algorithm? algorithm = null, string[]? versions = null);

    /// <summary>Adds a rule for POST requests.</summary>
    /// <param name="path">The route template without the API version prefix.</param>
    /// <param name="permission">Whether a match enters or skips the branch. <see langword="null"/> uses the configured permission.</param>
    /// <param name="algorithm">The path-matching algorithm. <see langword="null"/> uses the configured algorithm.</param>
    /// <param name="versions">The allowed API versions. <see langword="null"/> inherits the configured filter; an empty array removes the filter.</param>
    /// <returns>The current builder, for chaining.</returns>
    IGateBuilder Post(string path, Permission? permission = null, Algorithm? algorithm = null, string[]? versions = null);

    /// <summary>Adds a rule for PUT requests.</summary>
    /// <param name="path">The route template without the API version prefix.</param>
    /// <param name="permission">Whether a match enters or skips the branch. <see langword="null"/> uses the configured permission.</param>
    /// <param name="algorithm">The path-matching algorithm. <see langword="null"/> uses the configured algorithm.</param>
    /// <param name="versions">The allowed API versions. <see langword="null"/> inherits the configured filter; an empty array removes the filter.</param>
    /// <returns>The current builder, for chaining.</returns>
    IGateBuilder Put(string path, Permission? permission = null, Algorithm? algorithm = null, string[]? versions = null);

    /// <summary>Adds a rule for DELETE requests.</summary>
    /// <param name="path">The route template without the API version prefix.</param>
    /// <param name="permission">Whether a match enters or skips the branch. <see langword="null"/> uses the configured permission.</param>
    /// <param name="algorithm">The path-matching algorithm. <see langword="null"/> uses the configured algorithm.</param>
    /// <param name="versions">The allowed API versions. <see langword="null"/> inherits the configured filter; an empty array removes the filter.</param>
    /// <returns>The current builder, for chaining.</returns>
    IGateBuilder Delete(string path, Permission? permission = null, Algorithm? algorithm = null, string[]? versions = null);

    /// <summary>Adds a rule for PATCH requests.</summary>
    /// <param name="path">The route template without the API version prefix.</param>
    /// <param name="permission">Whether a match enters or skips the branch. <see langword="null"/> uses the configured permission.</param>
    /// <param name="algorithm">The path-matching algorithm. <see langword="null"/> uses the configured algorithm.</param>
    /// <param name="versions">The allowed API versions. <see langword="null"/> inherits the configured filter; an empty array removes the filter.</param>
    /// <returns>The current builder, for chaining.</returns>
    IGateBuilder Patch(string path, Permission? permission = null, Algorithm? algorithm = null, string[]? versions = null);

    /// <summary>Adds a rule that includes matching requests in the branch, regardless of the configured default permission.</summary>
    /// <param name="path">The route template without the API version prefix.</param>
    /// <param name="method">One or more HTTP method flags. <see langword="null"/> uses the configured methods.</param>
    /// <param name="versions">The allowed API versions. <see langword="null"/> inherits the configured filter; an empty array removes the filter.</param>
    /// <param name="algorithm">The path-matching algorithm. <see langword="null"/> uses the configured algorithm.</param>
    /// <returns>The current builder, for chaining.</returns>
    IGateBuilder Grant(string path, Method? method = null, string[]? versions = null, Algorithm? algorithm = null);

    /// <summary>Adds a rule that skips the branch for matching requests, regardless of the configured default permission.</summary>
    /// <param name="path">The route template without the API version prefix.</param>
    /// <param name="method">One or more HTTP method flags. <see langword="null"/> uses the configured methods.</param>
    /// <param name="versions">The allowed API versions. <see langword="null"/> inherits the configured filter; an empty array removes the filter.</param>
    /// <param name="algorithm">The path-matching algorithm. <see langword="null"/> uses the configured algorithm.</param>
    /// <returns>The current builder, for chaining.</returns>
    IGateBuilder Deny(string path, Method? method = null, string[]? versions = null, Algorithm? algorithm = null);

    /// <summary>Adds a rule with explicit options, using the builder's defaults for omitted options.</summary>
    /// <param name="path">The route template without the API version prefix. Typed placeholders occupy a whole segment, for example <c>orders/{int}</c>.</param>
    /// <param name="method">One or more HTTP method flags. <see langword="null"/> uses the configured methods.</param>
    /// <param name="permission">Whether a match enters or skips the branch. <see langword="null"/> uses the configured permission.</param>
    /// <param name="algorithm">Whether to match the complete path or a prefix of whole segments. <see langword="null"/> uses the configured algorithm.</param>
    /// <param name="versions">The allowed API versions. <see langword="null"/> inherits the configured filter; an empty array matches both versioned and unversioned requests.</param>
    /// <returns>The current builder, for chaining.</returns>
    /// <exception cref="ArgumentException">The template or a version filter is invalid.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An explicit or inherited method, permission, or algorithm value is unsupported.</exception>
    IGateBuilder Add(string path, Method? method = null, Permission? permission = null, Algorithm? algorithm = null, string[]? versions = null);

    /// <summary>Includes requests with supported HTTP methods when no specific rule matches.</summary>
    /// <returns>The current builder, for chaining.</returns>
    /// <exception cref="InvalidOperationException">A fallback has already been configured.</exception>
    IGateBuilder OtherwiseGrant();

    /// <summary>Skips the branch when no specific rule matches.</summary>
    /// <returns>The current builder, for chaining.</returns>
    /// <exception cref="InvalidOperationException">A fallback has already been configured.</exception>
    IGateBuilder OtherwiseDeny();

    /// <summary>An alias for <see cref="OtherwiseGrant"/>.</summary>
    /// <returns>The current builder, for chaining.</returns>
    /// <exception cref="InvalidOperationException">A fallback has already been configured.</exception>
    IGateBuilder GrantAll();

    /// <summary>An alias for <see cref="OtherwiseDeny"/>.</summary>
    /// <returns>The current builder, for chaining.</returns>
    /// <exception cref="InvalidOperationException">A fallback has already been configured.</exception>
    IGateBuilder DenyAll();

    /// <summary>Builds the rule set without modifying the builder.</summary>
    /// <returns>A read-only snapshot of the rules configured so far. Later additions to the builder do not change this collection.</returns>
    IReadOnlyCollection<Template> Build();
}
