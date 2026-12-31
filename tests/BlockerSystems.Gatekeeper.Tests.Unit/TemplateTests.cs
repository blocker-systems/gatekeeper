using BlockerSystems.Gatekeeper.Enums;
using BlockerSystems.Gatekeeper.Perimeter;
using FluentAssertions;

namespace BlockerSystems.Gatekeeper.Tests.Unit;

public class TemplateTests
{
    [Fact]
    public void VersionsReturnsACopyWithoutChangingTheBuiltRule()
    {
        string[] configured = ["v1"];
        var rules = GateBuilder.CreateDefaultBuilder().Get("orders", versions: configured).Build();
        var rule = rules.Single();

        configured[0] = "2";
        rule.Versions![0] = "3";

        rule.Versions.Should().Equal("1");
        Bouncer.IsAllowed("/api/v1/orders", "GET", rules).Should().BeTrue();
        Bouncer.IsAllowed("/api/v2/orders", "GET", rules).Should().BeFalse();
        Bouncer.IsAllowed("/api/v3/orders", "GET", rules).Should().BeFalse();
    }

    [Fact]
    public void ToStringWritesIndentedJsonWithNamedEnumsAndNormalizedVersions()
    {
        var rule = GateBuilder.CreateDefaultBuilder()
            .Deny("/orders/{int}/", Method.Get | Method.Head, versions: ["V1", "1.2"], algorithm: Algorithm.Exact)
            .Build().Single();

        rule.ToString().Should().Be("""
            {
              "Path": "/orders/{int}",
              "Algorithm": "Exact",
              "Permission": "Deny",
              "Method": "Get, Head",
              "Versions": [
                "1",
                "1.2"
              ]
            }
            """.ReplaceLineEndings());
    }

    [Fact]
    public void ToStringPreservesTheFallbackPathAndNullVersions()
    {
        var rule = GateBuilder.CreateDefaultBuilder().OtherwiseGrant().Build().Single();

        rule.ToString().Should().Be("""
            {
              "Path": "~!@#$%^&*()_+/-?<>|",
              "Algorithm": "StartsWith",
              "Permission": "Grant",
              "Method": "All",
              "Versions": null
            }
            """.ReplaceLineEndings());
    }
}
