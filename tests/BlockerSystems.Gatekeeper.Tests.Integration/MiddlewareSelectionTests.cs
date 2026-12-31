using System.Net;
using System.Net.Http.Headers;
using BlockerSystems.Gatekeeper.Tests.Integration.Fixtures;
using FluentAssertions;
using FluentAssertions.Execution;

namespace BlockerSystems.Gatekeeper.Tests.Integration;

public sealed class MiddlewareSelectionTests(ApiFixture fixture)
{
    [Theory]
    [InlineData("GET", "/minimal/marked", true)]
    [InlineData("GET", "/minimal/unmarked", false)]
    [InlineData("GET", "/controller/inherited", true)]
    [InlineData("GET", "/controller/denied", false)]
    [InlineData("GET", "/controller/post-only", false)]
    [InlineData("POST", "/controller/post-only", true)]
    public Task SelectsMiddlewareUsingEndpointMetadata(string method, string path, bool middlewareRan)
    {
        return AssertResponse(method, path, attributeBranchRan: middlewareRan, routeBranchRan: false);
    }

    [Theory]
    [InlineData("GET", false)]
    [InlineData("POST", true)]
    public Task SelectsMiddlewareUsingOnlyTheMostSignificantEndpointMetadata(string method, bool middlewareRan)
    {
        return AssertResponse(method, "/minimal/ordered-metadata", attributeBranchRan: middlewareRan, routeBranchRan: false);
    }

    [Theory]
    [InlineData("GET", "/rules/orders/42", true)]
    [InlineData("GET", "/api/v1/rules/orders/42", true)]
    [InlineData("GET", "/mounted/api/v1/rules/orders/42", true)]
    [InlineData("GET", "/rules/orders/13", false)]
    [InlineData("GET", "/api/v1/rules/orders/13", false)]
    [InlineData("POST", "/rules/orders/42", false)]
    public Task SelectsMiddlewareUsingOrderedRouteRules(string method, string path, bool middlewareRan)
    {
        return AssertResponse(method, path, attributeBranchRan: false, routeBranchRan: middlewareRan);
    }

    private async Task AssertResponse(string method, string path, bool attributeBranchRan, bool routeBranchRan)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        using var response = await fixture.Client.SendAsync(request, TestContext.Current.CancellationToken);

        using var scope = new AssertionScope($"{method} {path}");
        response.StatusCode.Should().Be(HttpStatusCode.OK, "the endpoint should run even if the middleware branch is skipped");
        AssertBranchHeader(response.Headers, ApiFixture.AttributeHeader, attributeBranchRan);
        AssertBranchHeader(response.Headers, ApiFixture.RouteHeader, routeBranchRan);
    }

    private static void AssertBranchHeader(HttpResponseHeaders headers, string name, bool branchRan)
    {
        if (branchRan)
            headers.Should().Contain(header => header.Key.Equals(name, StringComparison.OrdinalIgnoreCase));
        else
            headers.Should().NotContain(header => header.Key.Equals(name, StringComparison.OrdinalIgnoreCase));
    }
}
