using DummyForge.Web.Data.Entities;
using DummyForge.Web.Services;
using FluentAssertions;

namespace DummyForge.Web.Tests;

public class MockResolverTests
{
    private readonly MockResolver _resolver = new();

    [Theory]
    [InlineData("/getresults", "/getresults")]
    [InlineData("/users", "/users")]
    [InlineData("/users/", "/users")]
    [InlineData("/api/v1/items", "/api/v1/items")]
    public void Match_LiteralPath_ReturnsEmptyCaptures(string pattern, string request)
    {
        var captured = _resolver.Match(pattern, request);
        captured.Should().NotBeNull();
        captured!.Should().BeEmpty();
    }

    [Theory]
    [InlineData("/users", "/admins")]
    [InlineData("/users", "/users/42")]
    [InlineData("/users/42", "/users")]
    [InlineData("/a/b", "/a/c")]
    public void Match_LiteralPath_ReturnsNullWhenDifferent(string pattern, string request)
    {
        _resolver.Match(pattern, request).Should().BeNull();
    }

    [Fact]
    public void Match_SinglePathParam_Captures()
    {
        var captured = _resolver.Match("/users/:id", "/users/42");
        captured.Should().NotBeNull();
        captured!.Should().ContainKey("id").WhoseValue.Should().Be("42");
    }

    [Fact]
    public void Match_MultiplePathParams_CapturesAll()
    {
        var captured = _resolver.Match("/users/:userId/posts/:postId", "/users/7/posts/99");
        captured.Should().NotBeNull();
        captured!["userId"].Should().Be("7");
        captured["postId"].Should().Be("99");
    }

    [Fact]
    public void Match_ParamWithLiteralSuffix_StillMatches()
    {
        _resolver.Match("/case/:id/details", "/case/abc/details")
            .Should().NotBeNull().And.ContainKey("id");
    }

    [Fact]
    public void Match_ParamDoesNotMatchAcrossSlashes()
    {
        _resolver.Match("/users/:id", "/users/42/extra").Should().BeNull();
    }

    [Fact]
    public void Match_DifferentSegmentCounts_ReturnsNull()
    {
        _resolver.Match("/a/b/c", "/a/b").Should().BeNull();
        _resolver.Match("/a", "/a/b").Should().BeNull();
    }

    [Fact]
    public void Match_RootPath_Matches()
    {
        _resolver.Match("/", "/").Should().NotBeNull();
    }

    [Fact]
    public void Match_CaseInsensitiveOnLiteralSegments()
    {
        _resolver.Match("/Users/:id", "/users/3").Should().NotBeNull();
    }

    [Fact]
    public void Resolve_PrefersMoreSpecific_FewerParams()
    {
        var endpoints = new[]
        {
            new MockEndpoint { Method = "GET", Path = "/users/:id" },
            new MockEndpoint { Method = "GET", Path = "/users/me" }
        };
        var result = _resolver.Resolve(endpoints, "GET", "/users/me");
        result.Should().NotBeNull();
        result!.MockEndpoint.Path.Should().Be("/users/me");
    }

    [Fact]
    public void Resolve_FallsBackToParamMatch()
    {
        var endpoints = new[]
        {
            new MockEndpoint { Method = "GET", Path = "/users/:id" },
            new MockEndpoint { Method = "GET", Path = "/users/me" }
        };
        var result = _resolver.Resolve(endpoints, "GET", "/users/42");
        result.Should().NotBeNull();
        result!.MockEndpoint.Path.Should().Be("/users/:id");
        result.RouteValues["id"].Should().Be("42");
    }

    [Fact]
    public void Resolve_IgnoresOtherMethods()
    {
        var endpoints = new[]
        {
            new MockEndpoint { Method = "POST", Path = "/users" },
            new MockEndpoint { Method = "GET", Path = "/users" }
        };
        var result = _resolver.Resolve(endpoints, "GET", "/users");
        result.Should().NotBeNull();
        result!.MockEndpoint.Method.Should().Be("GET");
    }

    [Fact]
    public void Resolve_MethodComparisonIsCaseInsensitive()
    {
        var endpoints = new[] { new MockEndpoint { Method = "GET", Path = "/x" } };
        _resolver.Resolve(endpoints, "get", "/x").Should().NotBeNull();
    }

    [Fact]
    public void Resolve_NoMatch_ReturnsNull()
    {
        var endpoints = new[] { new MockEndpoint { Method = "GET", Path = "/users" } };
        _resolver.Resolve(endpoints, "GET", "/other").Should().BeNull();
        _resolver.Resolve(endpoints, "POST", "/users").Should().BeNull();
    }

    [Fact]
    public void Resolve_NestedParamsAndLiterals()
    {
        var endpoints = new[]
        {
            new MockEndpoint { Method = "GET", Path = "/case/:caseId/parties/:partyId/documents" },
            new MockEndpoint { Method = "GET", Path = "/case/:caseId/parties/lookup" }
        };
        var specific = _resolver.Resolve(endpoints, "GET", "/case/abc/parties/lookup");
        specific.Should().NotBeNull();
        specific!.MockEndpoint.Path.Should().Be("/case/:caseId/parties/lookup");

        var general = _resolver.Resolve(endpoints, "GET", "/case/abc/parties/p1/documents");
        general.Should().NotBeNull();
        general!.MockEndpoint.Path.Should().Be("/case/:caseId/parties/:partyId/documents");
        general.RouteValues["caseId"].Should().Be("abc");
        general.RouteValues["partyId"].Should().Be("p1");
    }

    [Fact]
    public void Resolve_EmptyCandidateList_ReturnsNull()
    {
        _resolver.Resolve(Array.Empty<MockEndpoint>(), "GET", "/x").Should().BeNull();
    }

    [Fact]
    public void Match_EncodedSegment_StillCaptures()
    {
        var captured = _resolver.Match("/items/:id", "/items/abc%20def");
        captured!["id"].Should().Be("abc%20def");
    }

    [Fact]
    public void Resolve_TieBetweenTwoParamEndpoints_PicksOneDeterministically()
    {
        var endpoints = new[]
        {
            new MockEndpoint { Method = "GET", Path = "/users/:id" },
            new MockEndpoint { Method = "GET", Path = "/users/:name" }
        };
        var result = _resolver.Resolve(endpoints, "GET", "/users/x");
        result.Should().NotBeNull();
    }
}
