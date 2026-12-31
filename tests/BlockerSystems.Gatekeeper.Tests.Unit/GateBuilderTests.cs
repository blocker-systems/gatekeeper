using BlockerSystems.Gatekeeper.Enums;
using BlockerSystems.Gatekeeper.Perimeter;
using FluentAssertions;

namespace BlockerSystems.Gatekeeper.Tests.Unit;

public class GateBuilderTests
{
    [Theory]
    [InlineData("orders/{unknown}")]
    [InlineData("orders/{int2}")]
    [InlineData("orders/{int")]
    [InlineData("orders/{int?}/items")]
    [InlineData("orders/{int?}/{guid}")]
    [InlineData("orders//items")]
    [InlineData("//orders")]
    [InlineData("orders//")]
    [InlineData("//")]
    [InlineData("/api/v1//orders")]
    [InlineData("/api/v1//")]
    [InlineData(" ")]
    public void RejectsInvalidTemplatesWhenTheyAreAdded(string path)
    {
        var builder = GateBuilder.CreateDefaultBuilder();

        Action addRule = () => builder.Get(path);

        addRule.Should().ThrowExactly<ArgumentException>().WithParameterName("path");
    }

    [Theory]
    [InlineData("/api/v1")]
    [InlineData("API/v1.2/")]
    [InlineData("/Api/V1.2/orders/")]
    public void RejectsVersionPrefixInRulePaths(string path)
    {
        var builder = GateBuilder.CreateDefaultBuilder();

        Action addRule = () => builder.Get(path);

        addRule.Should().ThrowExactly<ArgumentException>().WithParameterName("path")
            .WithMessage("*Use the versions argument*");
    }

    [Theory]
    [InlineData("/", "/")]
    [InlineData("orders/", "/orders")]
    [InlineData("api/v1beta/orders/", "/api/v1beta/orders")]
    public void NormalizesRootAndTrailingSlash(string path, string expectedPath)
    {
        var rules = GateBuilder.CreateDefaultBuilder().Get(path, algorithm: Algorithm.Exact).Build();

        rules.Should().ContainSingle().Which.Path.Should().Be(expectedPath);
        Bouncer.IsAllowed(expectedPath, "GET", rules).Should().BeTrue();
    }

    [Theory]
    [InlineData("latest")]
    [InlineData("1.2.3")]
    [InlineData("1beta2")]
    [InlineData("")]
    public void RejectsInvalidVersionFiltersWhenTheyAreAdded(string version)
    {
        var builder = GateBuilder.CreateDefaultBuilder();

        Action addRule = () => builder.Get("orders", versions: [version]);

        addRule.Should().ThrowExactly<ArgumentException>().WithParameterName("versions");
    }

    [Theory]
    [InlineData(true, Permission.Grant)]
    [InlineData(false, Permission.Deny)]
    public void CanBuildWithOnlyAFallback(bool allow, Permission permission)
    {
        var builder = GateBuilder.CreateDefaultBuilder();
        var rules = (allow ? builder.OtherwiseGrant() : builder.OtherwiseDeny()).Build();

        rules.Should().ContainSingle().Which.Permission.Should().Be(permission);
        Bouncer.IsAllowed("/orders", "GET", rules).Should().Be(allow);
    }

    [Fact]
    public void CanGrantAllAfterGrantingASpecificRoute()
    {
        var rules = GateBuilder.CreateDefaultBuilder().Grant("orders").OtherwiseGrant().Build();

        Bouncer.IsAllowed("/orders", "GET", rules).Should().BeTrue();
        Bouncer.IsAllowed("/customers", "GET", rules).Should().BeTrue();
    }

    [Fact]
    public void CanDenyAllAfterDenyingASpecificRoute()
    {
        var rules = GateBuilder.CreateDefaultBuilder().Deny("orders").OtherwiseDeny().Build();

        Bouncer.IsAllowed("/orders", "GET", rules).Should().BeFalse();
        Bouncer.IsAllowed("/customers", "GET", rules).Should().BeFalse();
    }

    [Fact]
    public void RejectsADuplicateFallbackWhenItIsAdded()
    {
        var builder = GateBuilder.CreateDefaultBuilder();
        var rules = builder.Get("orders");
        builder.OtherwiseGrant();

        Action addSecondFallback = () => rules.OtherwiseDeny();

        addSecondFallback.Should().ThrowExactly<InvalidOperationException>();
    }

    [Fact]
    public void CanBuildImmediatelyAfterADenyRule()
    {
        var rules = GateBuilder.CreateDefaultBuilder().Deny("orders").Build();

        rules.Should().ContainSingle().Which.Permission.Should().Be(Permission.Deny);
    }

    [Fact]
    public void SpecificRulesCanBeAddedAfterAFallbackAndStillTakePrecedence()
    {
        var rules = GateBuilder.CreateDefaultBuilder().OtherwiseGrant().Deny("health").Build();

        Bouncer.IsAllowed("/health", "GET", rules).Should().BeFalse();
        Bouncer.IsAllowed("/orders", "GET", rules).Should().BeTrue();
    }

    [Fact]
    public void RuleHelpersInheritDefaultsForOptionsTheyDoNotSpecify()
    {
        var rules = GateBuilder.CreateGateBuilder(config =>
            {
                config.Method = Method.Head;
                config.Permission = Permission.Deny;
                config.Algorithm = Algorithm.Exact;
                config.Versions = ["2"];
            })
            .Add("add")
            .Get("get")
            .Post("post")
            .Put("put")
            .Delete("delete")
            .Patch("patch")
            .Grant("grant")
            .Deny("deny")
            .Build();

        rules.Select(rule => rule.Method).Should().Equal(
            Method.Head, Method.Get, Method.Post, Method.Put, Method.Delete, Method.Patch, Method.Head, Method.Head);
        rules.Should().AllSatisfy(rule =>
        {
            rule.Permission.Should().Be(rule.Path == "/grant" ? Permission.Grant : Permission.Deny);
            rule.Algorithm.Should().Be(Algorithm.Exact);
            rule.Versions.Should().Equal("2");
        });
    }

    [Fact]
    public void ExplicitOptionsOverrideDefaultsAndAnEmptyArrayClearsTheVersionFilter()
    {
        var rules = GateBuilder.CreateGateBuilder(config =>
            {
                config.Method = Method.Post;
                config.Permission = Permission.Grant;
                config.Algorithm = Algorithm.Exact;
                config.Versions = ["2"];
            })
            .Deny("health", method: Method.Get, algorithm: Algorithm.StartsWith, versions: [])
            .OtherwiseGrant()
            .Build();

        Bouncer.IsAllowed("/health/details", "GET", rules).Should().BeFalse();
        Bouncer.IsAllowed("/health/details", "POST", rules).Should().BeTrue();
        Bouncer.IsAllowed("/orders", "GET", rules).Should().BeTrue();
    }

    [Fact]
    public void BuildingTakesASnapshotOfTheRules()
    {
        var builder = GateBuilder.CreateDefaultBuilder().Get("orders");
        var snapshot = builder.Build();
        builder.Post("orders");

        snapshot.Should().ContainSingle();
        builder.Build().Should().HaveCount(2);
    }
}
