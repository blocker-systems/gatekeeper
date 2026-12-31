using System.Globalization;
using BlockerSystems.Gatekeeper.Enums;
using BlockerSystems.Gatekeeper.Extensions;
using BlockerSystems.Gatekeeper.Models;
using BlockerSystems.Gatekeeper.Perimeter;
using FluentAssertions;
using FluentAssertions.Execution;
using Microsoft.AspNetCore.Http;
using NSubstitute;

namespace BlockerSystems.Gatekeeper.Tests.Unit;

public class BouncerTests
{
    [Theory]
    [InlineData("/api/v1/orders/42", "GET", true)]
    [InlineData("/api/v1/ORDERS/42", "GET", true)]
    [InlineData("/api/v1/orders/abc", "GET", false)]
    [InlineData("/api/v1/orders/42/details", "GET", false)]
    [InlineData("/api/v1/orders/42", "POST", false)]
    [InlineData("/orders/42", "GET", true)]
    [InlineData("/orders/42/details", "GET", false)]
    [InlineData("/orders/abc", "GET", false)]
    [InlineData("/orders/42", "POST", false)]
    public void ExactRuleMatchesThePathConstraintAndMethod(string path, string method, bool expected)
    {
        var rules = GateBuilder.CreateDefaultBuilder()
            .Get("orders/{int}", algorithm: Algorithm.Exact)
            .Build();

        AssertMatch(rules, path, method, expected);
    }

    [Theory]
    [InlineData("/api/v2/client", false)]
    [InlineData("/api/v1/client", true)]
    [InlineData("/api/v2/orders", true)]
    [InlineData("/client", true)]
    public void SpecificVersionRuleTakesPrecedenceOverWildcard(string path, bool expected)
    {
        var rules = GateBuilder.CreateDefaultBuilder()
            .Deny("client", versions: ["2"], algorithm: Algorithm.Exact)
            .GrantAll()
            .Build();

        AssertMatch(rules, path, "GET", expected);
    }

    [Theory]
    [InlineData("/api/v1/orders/42", true)]
    [InlineData("/API/V1.1/orders/42", true)]
    [InlineData("/api/v2/orders/42", false)]
    [InlineData("/api/v1.2/orders/42", false)]
    [InlineData("/api/v1beta/orders/42", false)]
    [InlineData("/api/orders/42", false)]
    [InlineData("/orders/42", false)]
    public void ExplicitVersionsRequireAMatchingApiPrefix(string path, bool expected)
    {
        var rules = GateBuilder.CreateDefaultBuilder()
            .Get("orders/{int}", algorithm: Algorithm.Exact, versions: ["1", "1.1"])
            .Build();

        AssertMatch(rules, path, "GET", expected);
    }

    [Theory]
    [InlineData("api/orders/{int}", "/api/orders/42")]
    [InlineData("catalog/v2/items/{int}", "/catalog/v2/items/42")]
    [InlineData("catalog/v2/items/{int}", "/api/v1/catalog/v2/items/42")]
    [InlineData("api/v1beta/orders/{int}", "/api/v1beta/orders/42")]
    public void OnlyLeadingCompleteApiVersionSegmentsAreStripped(string template, string path)
    {
        var rules = GateBuilder.CreateDefaultBuilder()
            .Get(template, algorithm: Algorithm.Exact, versions: [])
            .Build();

        AssertMatch(rules, path, "GET", true);
    }

    [Theory]
    [InlineData("orders", "/orders", Algorithm.StartsWith, true)]
    [InlineData("orders", "/orders/history", Algorithm.StartsWith, true)]
    [InlineData("orders", "/orders-history", Algorithm.StartsWith, false)]
    [InlineData("orders/{int}", "/orders/42/items", Algorithm.StartsWith, true)]
    [InlineData("orders/{int}", "/orders/42/items", Algorithm.Exact, false)]
    [InlineData("orders/{int}", "/orders//42", Algorithm.Exact, false)]
    [InlineData("orders/{int}", "/orders/42/", Algorithm.Exact, true)]
    [InlineData("orders/{int?}/{guid?}", "/orders", Algorithm.Exact, true)]
    [InlineData("orders/{int?}/{guid?}", "/orders/42", Algorithm.Exact, true)]
    [InlineData("orders/{int?}/{guid?}", "/orders/42/items", Algorithm.Exact, false)]
    [InlineData("/", "/", Algorithm.Exact, true)]
    [InlineData("/", "/api/v1", Algorithm.Exact, true)]
    [InlineData("/", "/orders", Algorithm.Exact, false)]
    public void MatchesWholeSegments(string template, string path, Algorithm algorithm, bool expected)
    {
        var rules = GateBuilder.CreateDefaultBuilder().Get(template, algorithm: algorithm).Build();

        AssertMatch(rules, path, "GET", expected);
    }

    [Theory]
    [InlineData("GET", true)]
    [InlineData("POST", false)]
    [InlineData("HEAD", false)]
    public void GrantHonorsTheSpecifiedMethod(string method, bool expected)
    {
        var rules = GateBuilder.CreateDefaultBuilder().Grant("orders", method: Method.Get).Build();

        AssertMatch(rules, "/orders", method, expected);
    }

    [Theory]
    [InlineData("HEAD", true)]
    [InlineData("head", true)]
    [InlineData("OPTIONS", false)]
    [InlineData("All", false)]
    [InlineData("1", false)]
    [InlineData("Get, Post", false)]
    public void SupportedMethodsAreConsistentAcrossRuleTypes(string method, bool expected)
    {
        var allMethods = GateBuilder.CreateDefaultBuilder().Add("orders").Build();
        var fallback = GateBuilder.CreateDefaultBuilder().GrantAll().Build();
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        context.SetEndpoint(new Endpoint(_ => Task.CompletedTask,
            new EndpointMetadataCollection(new BouncerAttribute<object>()), "test"));

        AssertMatch(allMethods, "/orders", method, expected);
        AssertMatch(fallback, "/orders", method, expected);
        Bouncer.IsAllowed<object>(context).Should().Be(expected, "the endpoint metadata applies only to supported methods");
    }

    [Theory]
    [InlineData("GET", (Permission)42, Method.Get, false)]
    [InlineData("GET", Permission.Grant, Method.Get | (Method)64, false)]
    [InlineData("GET", Permission.Deny, (Method)64, false)]
    [InlineData("GET", Permission.Deny, Method.Get, false)]
    [InlineData("POST", Permission.Deny, Method.Get, true)]
    public void SelectsBranchesOnlyForValidEndpointMetadata(string verb, Permission permission, Method methods, bool expected)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = verb;
        var endpoint = new Endpoint(_ => Task.CompletedTask,
            new EndpointMetadataCollection(new BouncerAttribute<object> { Permission = permission, Method = methods }), "test");

        HttpContextExtensions.SetEndpoint(context, endpoint);
        context.GetEndpoint().Should().BeSameAs(endpoint);
        HttpContextExtensions.GetEndpoint(context).Should().BeSameAs(endpoint);
        Bouncer.IsAllowed<object>(context).Should().Be(expected);
    }

    [Fact]
    public void UsesTheFirstFallbackWhenIndependentlyBuiltRulesAreCombined()
    {
        var denyFallback = GateBuilder.CreateDefaultBuilder().Get("orders").DenyAll().Build();
        var grantFallback = GateBuilder.CreateDefaultBuilder().GrantAll().Build();

        AssertMatch(denyFallback.Concat(grantFallback), "/client", "GET", false);
        AssertMatch(grantFallback.Concat(denyFallback), "/client", "GET", true);
    }

    [Fact]
    public void SpecificRuleTakesPrecedenceOverAnEarlierFallback()
    {
        var fallback = GateBuilder.CreateDefaultBuilder().GrantAll().Build();
        var specific = GateBuilder.CreateDefaultBuilder().Add("orders", permission: Permission.Deny).Build();

        AssertMatch(fallback.Concat(specific), "/orders", "GET", false);
    }

    [Theory]
    [InlineData("ABCxyz", true)]
    [InlineData("ABC123", false)]
    [InlineData("123ABC", false)]
    [InlineData("a-b", false)]
    [InlineData("café", false)]
    [InlineData("", false)]
    public void AlphaConstraintRequiresOnlyAsciiLetters(string value, bool expected)
    {
        var rules = GateBuilder.CreateDefaultBuilder().Get("names/{alpha}", algorithm: Algorithm.Exact).Build();

        AssertMatch(rules, $"/names/{value}", "GET", expected);
    }

    [Theory]
    [InlineData("2024-02-29", true)]
    [InlineData("2024-02-29T13:45:00Z", true)]
    [InlineData("2023-02-29", false)]
    [InlineData("true", false)]
    [InlineData("false", false)]
    [InlineData("not-a-date", false)]
    public void DateTimeConstraintMatchesDatesAndTimesRatherThanBooleans(string value, bool expected)
    {
        var rules = GateBuilder.CreateDefaultBuilder().Get("dates/{datetime}", algorithm: Algorithm.Exact).Build();

        AssertMatch(rules, $"/dates/{value}", "GET", expected);
    }

    [Theory]
    [InlineData("alphanumeric", "Books42", true)]
    [InlineData("alphanumeric", "Books", true)]
    [InlineData("alphanumeric", "42", true)]
    [InlineData("alphanumeric", "books-42", false)]
    [InlineData("alphanumeric", "books_42", false)]
    [InlineData("alphanumeric", "café42", false)]
    [InlineData("slug", "books-42", true)]
    [InlineData("slug", "Books-42", true)]
    [InlineData("slug", "books42", true)]
    [InlineData("slug", "new-books-42", true)]
    [InlineData("slug", "-books", false)]
    [InlineData("slug", "books-", false)]
    [InlineData("slug", "books--42", false)]
    [InlineData("slug", "books_42", false)]
    [InlineData("slug", "", false)]
    public void MatchesAlphanumericAndSlugConstraints(string constraint, string value, bool expected)
    {
        var template = "items/{" + constraint + "}";
        var rules = GateBuilder.CreateDefaultBuilder().Get(template, algorithm: Algorithm.Exact).Build();

        AssertMatch(rules, $"/items/{value}", "GET", expected);
    }

    [Theory]
    [InlineData("int", "2147483647", true)]
    [InlineData("int", "-2147483648", true)]
    [InlineData("int", "2147483648", false)]
    [InlineData("long", "2147483648", true)]
    [InlineData("long", "9223372036854775807", true)]
    [InlineData("long", "-9223372036854775808", true)]
    [InlineData("long", "9223372036854775808", false)]
    [InlineData("long", "3.14", false)]
    [InlineData("date", "2024-02-29", true)]
    [InlineData("date", "2023-02-29", false)]
    [InlineData("date", "2024-2-9", false)]
    [InlineData("date", "2024-02-29T13:45:00Z", false)]
    [InlineData("any", "anything_goes-42", true)]
    [InlineData("any", "café", true)]
    [InlineData("any", "", false)]
    [InlineData("any", "first/second", false)]
    public void MatchesIntegerDateAndAnySegmentConstraints(string constraint, string value, bool expected)
    {
        var template = "items/{" + constraint + "}";
        var rules = GateBuilder.CreateDefaultBuilder().Get(template, algorithm: Algorithm.Exact).Build();

        AssertMatch(rules, $"/items/{value}", "GET", expected);
    }

    [Theory]
    [InlineData("decimal", false)]
    [InlineData("double", true)]
    [InlineData("float", true)]
    public void FractionalConstraintsUseInvariantCultureAndPreserveNumberStyles(string constraint, bool supportsExponent)
    {
        var rules = GateBuilder.CreateDefaultBuilder().Get("items/{" + constraint + "}", algorithm: Algorithm.Exact).Build();
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");

            AssertMatch(rules, "/items/12.5", "GET", true);
            AssertMatch(rules, "/items/1,234.5", "GET", true);
            AssertMatch(rules, "/items/1.25e2", "GET", supportsExponent);
            AssertMatch(rules, "/items/1\u202F234,5", "GET", false);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    private static void AssertMatch(IEnumerable<Template> rules, string path, string method, bool expected)
    {
        var request = Substitute.For<HttpRequest>();
        request.Path.Returns(new PathString(path));
        request.Method.Returns(method);

        var ruleSnapshot = rules.ToArray();
        using var scope = new AssertionScope($"{method} {path}");
        Bouncer.IsAllowed(path, method, ruleSnapshot).Should().Be(expected, "the string overload should apply the rules");
        Bouncer.IsAllowed(request, ruleSnapshot).Should().Be(expected, "the request overload should apply the same rules");
    }
}
