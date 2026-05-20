using System.Text.RegularExpressions;

namespace DummyForge.Web.Services;

public static partial class SlugValidator
{
    [GeneratedRegex("^[a-z0-9][a-z0-9_-]{1,38}[a-z0-9]$", RegexOptions.IgnoreCase)]
    private static partial Regex Pattern();

    public static Result Validate(string? slug)
    {
        if (string.IsNullOrWhiteSpace(slug))
            return Result.Fail("Slug is required.");
        slug = slug.Trim();
        if (slug.Length < 3 || slug.Length > 40)
            return Result.Fail("Slug must be between 3 and 40 characters.");
        if (!Pattern().IsMatch(slug))
            return Result.Fail("Slug may contain lowercase letters, numbers, dashes and underscores only.");
        if (ReservedSlugs.IsReserved(slug))
            return Result.Fail($"'{slug}' is a reserved slug.");
        return Result.Ok();
    }

    public static string Normalize(string slug) => slug.Trim().ToLowerInvariant();
}
