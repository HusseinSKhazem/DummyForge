using DummyForge.Web.Services;
using FluentAssertions;

namespace DummyForge.Web.Tests;

public class SlugValidatorTests
{
    [Theory]
    [InlineData("acme")]
    [InlineData("moj-service")]
    [InlineData("moj_service")]
    [InlineData("a1b2c3")]
    [InlineData("HUSSEIN")]
    public void Validate_AcceptsValidSlugs(string slug)
    {
        SlugValidator.Validate(slug).IsOk.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("ab")]
    [InlineData("-acme")]
    [InlineData("acme-")]
    [InlineData("acme!service")]
    [InlineData("acme/service")]
    public void Validate_RejectsInvalidSlugs(string? slug)
    {
        SlugValidator.Validate(slug).IsOk.Should().BeFalse();
    }

    [Theory]
    [InlineData("admin")]
    [InlineData("API")]
    [InlineData("dashboard")]
    [InlineData("_blazor")]
    public void Validate_RejectsReservedSlugs(string slug)
    {
        SlugValidator.Validate(slug).IsOk.Should().BeFalse();
    }

    [Fact]
    public void Validate_RejectsTooLong()
    {
        SlugValidator.Validate(new string('a', 41)).IsOk.Should().BeFalse();
    }

    [Fact]
    public void Normalize_LowercasesAndTrims()
    {
        SlugValidator.Normalize("  AcMe  ").Should().Be("acme");
    }
}
