namespace DummyForge.Web.Services;

public static class ReservedSlugs
{
    public static readonly HashSet<string> All = new(StringComparer.OrdinalIgnoreCase)
    {
        "api", "admin", "app", "auth", "login", "signup", "logout",
        "dashboard", "account", "settings", "static", "assets", "health",
        "swagger", "docs", "_blazor", "_framework", "_content", "error",
        "not-found", "favicon.png", "favicon.ico"
    };

    public static bool IsReserved(string slug) => All.Contains(slug);
}
