using DummyForge.Web.Services;

namespace DummyForge.Web.Middleware;

public class OwnerCookieMiddleware(RequestDelegate next)
{
    public const string CookieName = "dfowner";

    public async Task InvokeAsync(HttpContext ctx, OwnerContext owner)
    {
        var token = ctx.Request.Cookies[CookieName];
        if (string.IsNullOrWhiteSpace(token) || token.Length is < 24 or > 64)
        {
            token = GenerateToken();
            ctx.Response.Cookies.Append(CookieName, token, new CookieOptions
            {
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Expires = DateTimeOffset.UtcNow.AddYears(2),
                Secure = ctx.Request.IsHttps
            });
        }
        owner.Token = token;
        await next(ctx);
    }

    private static string GenerateToken()
    {
        var bytes = new byte[24];
        System.Security.Cryptography.RandomNumberGenerator.Fill(bytes);
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
