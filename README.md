# BlockerSystems.Gatekeeper

BlockerSystems.Gatekeeper lets ASP.NET Core run middleware only for selected requests. Define rules for versioned or unversioned paths, or opt endpoints in with `BouncerAttribute<TMiddleware>`.

Gatekeeper selects a middleware branch. A non-match skips the branch; it does not reject the request. Use ASP.NET Core authorization to control access.

Created by Londre Blocker and released under the [MIT License](https://github.com/blocker-systems/gatekeeper/blob/master/LICENSE).

## Installation

Gatekeeper targets .NET 11 and uses the ASP.NET Core shared framework. From your ASP.NET Core project's directory, run:

```sh
dotnet package add BlockerSystems.Gatekeeper
```

To install a prerelease, add `--prerelease` or pass its exact version with `--version`.

## Quick start

This example logs GET requests to `/orders/{id}`, where the ID is an integer. The same rule also matches `/api/v1/orders/{id}` if your app serves that path. To restrict the rule to version 1, pass `versions: ["1"]`.

```csharp
using BlockerSystems.Gatekeeper.Enums;
using BlockerSystems.Gatekeeper.Perimeter;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var rules = GateBuilder.CreateDefaultBuilder()
    .Get("orders/{int}", algorithm: Algorithm.Exact)
    .Build();

app.UseWhen(
    context => Bouncer.IsAllowed(context.Request, rules),
    branch => branch.Use(async (context, next) =>
    {
        app.Logger.LogInformation("Order request: {Path}", context.Request.Path);
        await next(context);
    }));

app.MapGet("/orders/{id:int}", (int id) => Results.Ok(new { id }));
app.Run();
```

See the [usage guide](https://github.com/blocker-systems/gatekeeper/blob/master/docs/usage.md) for rule precedence, typed path segments, and endpoint attributes.

## Build, test, and pack

Install the .NET 11 SDK. The solution contains the library and its xUnit v3 unit and integration tests, which use Microsoft.Testing.Platform. The integration tests run an in-process ASP.NET Core host; they don't require a database, Docker, or an external service.

```sh
dotnet build BlockerSystems.Gatekeeper.slnx --configuration Release
dotnet test --solution BlockerSystems.Gatekeeper.slnx --configuration Release
dotnet pack src/BlockerSystems.Gatekeeper/BlockerSystems.Gatekeeper.csproj --configuration Release
```

## Publish to NuGet.org

GitHub CI runs the tests and checks that a sample ASP.NET Core app builds against the packed library. The separate [publish workflow](https://github.com/blocker-systems/gatekeeper/blob/master/.github/workflows/publish-nuget.yml) repeats those checks on the release package before publishing it with [NuGet Trusted Publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing). Publishing runs when a `v`-prefixed version tag is pushed. The tag must point to a commit on the repository's default branch. The build job uploads the tested `.nupkg` as a GitHub Actions artifact; a separate job downloads and pushes it without rebuilding. Only the publish job has permission to request a publishing identity. No long-lived NuGet API key is needed.

1. In the GitHub repository's settings, create an environment named `nuget`. Add an Actions variable named `NUGET_USER` to that environment and set it to your NuGet.org profile username, not your email address.
2. On NuGet.org, open **Trusted Publishing** and create a policy owned by the account or organization that will own `BlockerSystems.Gatekeeper`. Enter the GitHub repository owner and name, `publish-nuget.yml` as the workflow filename, and `nuget` as the environment. If prompted for scopes, limit them to `BlockerSystems.Gatekeeper` and allow publishing new packages for the first release and new versions for subsequent releases.
3. Restrict creation and changes to `v*` tags to release maintainers using a GitHub repository ruleset.

To release, create and push a tag such as `v0.1.0-alpha.1` on a commit from the default branch. GitHub uses `0.1.0-alpha.1` for both the release build and the NuGet package. Stable tags such as `v1.2.3` work the same way. Choose a new tag for each release: NuGet.org does not overwrite existing versions. The tag is the source of truth for the published version. A local `dotnet pack` uses the SDK's default version unless you pass `-p:Version=...`.
