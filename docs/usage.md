# BlockerSystems.Gatekeeper usage guide

Gatekeeper decides whether a request enters a middleware branch. `Permission.Grant` includes the request in the branch; `Permission.Deny` skips the branch. Neither grants nor denies access to the endpoint itself.

## Route rules

Write template paths without the `/api/v{version}` prefix. A rule such as `orders/{int}` with no version filter matches both `/orders/42` and `/api/v1/orders/42`. Adding `versions: ["1", "2"]` restricts it to `/api/v1/orders/42` and `/api/v2/orders/42`; it no longer matches `/orders/42`. Use version strings without the `v` prefix.

Only a leading `/api/v{version}` on a request path is treated as version metadata. Rule templates with that prefix are rejected when added; use `versions:` instead. For an unversioned path such as `/api/orders/42`, use the template `api/orders/{int}`.

```csharp
using BlockerSystems.Gatekeeper.Enums;
using BlockerSystems.Gatekeeper.Perimeter;

var rules = GateBuilder.CreateDefaultBuilder()
    .Deny("orders/export", method: Method.Get, versions: ["2"], algorithm: Algorithm.Exact)
    .Add("orders/export", method: Method.Get, algorithm: Algorithm.Exact)
    .Build();
```

Pass the request and the rules to `Bouncer.IsAllowed(context.Request, rules)`, typically as the predicate for `app.UseWhen`. The first matching specific rule wins, so put exceptions before general rules. If no specific rule matches, the branch is skipped unless you set `OtherwiseGrant()` as the fallback. Use `OtherwiseDeny()` to make the skip fallback explicit.

Every rule returns the same `IGateBuilder`, so you can call `Build()` after any rule or use a fallback by itself. A builder accepts only one fallback, and specific rules always take precedence over it. `GrantAll()` and `DenyAll()` remain aliases for `OtherwiseGrant()` and `OtherwiseDeny()`.

- **Methods:** Use `Get`, `Post`, `Put`, `Delete`, or `Patch` for a single verb, or pass flags to `Add`, `Grant`, or `Deny`. For example, `Grant("orders", method: Method.Get | Method.Head)` includes both GET and HEAD. `Method.All` covers GET, POST, PUT, DELETE, PATCH, and HEAD. Other methods skip the branch, including when `OtherwiseGrant()` is configured.
- **Matching:** `Algorithm.Exact` matches the complete path. The default, `Algorithm.StartsWith`, matches whole leading segments: `orders` matches `/orders/history`, not `/orders-history`. Rule templates may have one leading slash and one trailing slash; empty segments elsewhere are rejected. A single trailing slash on a request is ignored. To match only the root, use `/` with `Algorithm.Exact`.
- **Variables:** A placeholder takes up an entire segment, as in `orders/{int}` or `customers/{guid}`. Use `?` for trailing optional placeholders, as in `orders/{int?}`. `int` matches a signed 32-bit integer and `long` matches a signed 64-bit integer. `date` matches a calendar date in `yyyy-MM-dd` format without a time. `any` matches one non-empty segment and does not cross slashes. Other supported types include `guid`, `bool`, `decimal`, `double`, and `float`. Numeric constraints use culture-independent parsing; use `.` for decimal fractions. The `alpha` constraint requires ASCII letters (`A`–`Z` or `a`–`z`) throughout the segment. `alphanumeric` also accepts digits, as in `Books42`. `slug` also allows single hyphens between groups, as in `new-books-42`, but not leading, trailing, or consecutive hyphens. The `datetime` constraint uses invariant-culture parsing; use ISO-style values such as `2024-02-29` or `2024-02-29T13:45:00Z` in URLs. Invalid placeholders, version filters, and optional-segment positions are rejected when rules are added.
- **Custom defaults:** `GateBuilder.CreateGateBuilder(...)` accepts a configuration callback. Omitted options use those defaults; explicit arguments override them. Verb helpers such as `Get()` always set their own HTTP method, and `Grant()` and `Deny()` always set their own permission. Pass `versions: []` to clear an inherited version filter for one rule.

The `HttpRequest` overload matches the application-relative `Request.Path`, not `PathBase` plus `Path`. If your app uses `UsePathBase`, put it before routing and the branch so the rule sees the path inside the app.

See the [quick start](../README.md#quick-start) for a complete route-rule example.

## Endpoint attributes

If you own the endpoints, attach metadata instead of writing a separate route template. For a middleware class named `RequestLoggingMiddleware`, register the branch **after routing** so Gatekeeper can see the selected endpoint:

```csharp
using BlockerSystems.Gatekeeper.Perimeter;

app.UseRouting();
app.UseWhen(
    Bouncer.IsAllowed<RequestLoggingMiddleware>,
    branch => branch.UseMiddleware<RequestLoggingMiddleware>());

app.MapGet("/status", () => Results.Ok())
    .WithMetadata(new BouncerAttribute<RequestLoggingMiddleware>());
```

For controllers, use `[Bouncer<RequestLoggingMiddleware>]` on a controller or action. An endpoint without matching metadata, or with an unknown permission or HTTP method flag, skips the branch. The attribute defaults to `Permission.Grant` for all six supported verbs. With `Permission.Deny`, the `Method` flags identify the verbs that should skip the branch. If multiple metadata entries apply to the same middleware type, Gatekeeper uses the last one in the endpoint's metadata order. An action can override its controller; method flags from earlier entries are not combined or used as a fallback.
