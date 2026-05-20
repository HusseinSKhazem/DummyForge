using System.Diagnostics;
using System.Text;
using System.Text.Json;
using DummyForge.Web.Data.Entities;
using DummyForge.Web.Services;

namespace DummyForge.Web.Middleware;

public static class MockServingEndpoint
{
    private const int MaxBodyBytesForLog = 8 * 1024;
    private static readonly string[] RedactedHeaders = ["Authorization", "Cookie"];

    public static void MapMockServing(this IEndpointRouteBuilder app)
    {
        app.Map("/{collectionSlug}/{**path}", HandleAsync)
            .DisableAntiforgery();
    }

    private static async Task HandleAsync(HttpContext ctx, string collectionSlug, string? path,
        ICollectionService collections, IEndpointService endpoints, IMockResolver resolver, IHitLogger hitLogger,
        IAiResponseService aiResponse, IScenarioService scenarioSvc, IScenarioRouter scenarioRouter)
    {
        var sw = Stopwatch.StartNew();
        var method = ctx.Request.Method;
        var fullPath = "/" + (path ?? "");
        if (fullPath.Length > 1 && fullPath.EndsWith('/'))
            fullPath = fullPath.TrimEnd('/');

        var requestBody = await ReadBodyForLogAsync(ctx);

        var coll = await collections.GetBySlugPublicAsync(collectionSlug, ctx.RequestAborted);
        if (coll is null)
        {
            await WriteNotFoundAsync(ctx, collectionSlug, method, fullPath);
            LogHit(hitLogger, null, null, method, ctx.Request.Path + ctx.Request.QueryString, ctx.Response.StatusCode, ctx, requestBody, sw);
            return;
        }

        var list = await endpoints.ListPublicAsync(coll.Id, ctx.RequestAborted);
        var match = resolver.Resolve(list, method, fullPath);
        if (match is null)
        {
            await WriteNotFoundAsync(ctx, collectionSlug, method, fullPath);
            LogHit(hitLogger, coll.Id, null, method, ctx.Request.Path + ctx.Request.QueryString, ctx.Response.StatusCode, ctx, requestBody, sw);
            return;
        }

        var ep = match.MockEndpoint;
        if (ep.LatencyMs > 0)
            await Task.Delay(ep.LatencyMs, ctx.RequestAborted);

        var responseBody = ep.ResponseBody ?? "";
        var statusCode = ep.StatusCode;

        if (ep.ScenarioMode != "none")
        {
            var scenarios = await scenarioSvc.ListPublicAsync(ep.Id, ctx.RequestAborted);
            if (scenarios.Count > 0)
            {
                var picked = scenarioRouter.Pick(ep.Id, ep.ScenarioMode, scenarios);
                responseBody = picked.ResponseBody ?? "";
                statusCode = picked.StatusCode;
            }
        }
        else if (ep.UseAiResponse)
        {
            responseBody = await aiResponse.GenerateAsync(responseBody, ep.AiHint, ctx.RequestAborted);
        }

        ApplyHeaders(ctx, ep);
        ctx.Response.StatusCode = statusCode;
        await ctx.Response.WriteAsync(responseBody, ctx.RequestAborted);

        LogHit(hitLogger, coll.Id, ep.Id, method, ctx.Request.Path + ctx.Request.QueryString, ep.StatusCode, ctx, requestBody, sw);
    }

    private static void ApplyHeaders(HttpContext ctx, MockEndpoint ep)
    {
        if (string.IsNullOrWhiteSpace(ep.ResponseHeaders)) return;
        try
        {
            var headers = JsonSerializer.Deserialize<Dictionary<string, string>>(ep.ResponseHeaders);
            if (headers is null) return;
            foreach (var (k, v) in headers)
            {
                if (string.IsNullOrWhiteSpace(k)) continue;
                if (k.Equals("Content-Length", StringComparison.OrdinalIgnoreCase)) continue;
                ctx.Response.Headers[k] = v;
            }
        }
        catch (JsonException) { }
    }

    private static async Task WriteNotFoundAsync(HttpContext ctx, string slug, string method, string path)
    {
        ctx.Response.StatusCode = 404;
        ctx.Response.ContentType = "application/json; charset=utf-8";
        var payload = JsonSerializer.Serialize(new
        {
            error = "No mock endpoint matches this request",
            collection = slug,
            method,
            path
        });
        await ctx.Response.WriteAsync(payload, ctx.RequestAborted);
    }

    private static async Task<string?> ReadBodyForLogAsync(HttpContext ctx)
    {
        if (ctx.Request.ContentLength == 0) return null;
        if (!HasBody(ctx.Request.Method)) return null;
        ctx.Request.EnableBuffering();
        var buffer = new byte[MaxBodyBytesForLog];
        var read = 0;
        int n;
        while (read < buffer.Length && (n = await ctx.Request.Body.ReadAsync(buffer.AsMemory(read, buffer.Length - read))) > 0)
            read += n;
        ctx.Request.Body.Position = 0;
        if (read == 0) return null;
        var text = Encoding.UTF8.GetString(buffer, 0, read);
        return text;
    }

    private static bool HasBody(string method) =>
        method is "POST" or "PUT" or "PATCH" or "DELETE";

    private static void LogHit(IHitLogger logger, Guid? collId, Guid? epId, string method, string fullPath, int status, HttpContext ctx, string? body, Stopwatch sw)
    {
        sw.Stop();
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var h in ctx.Request.Headers)
        {
            headers[h.Key] = RedactedHeaders.Any(r => string.Equals(r, h.Key, StringComparison.OrdinalIgnoreCase))
                ? "[REDACTED]"
                : h.Value.ToString();
        }
        logger.Log(new HitLog
        {
            CollectionId = collId,
            EndpointId = epId,
            Method = method,
            Path = fullPath,
            StatusCode = status,
            RequestHeaders = JsonSerializer.Serialize(headers),
            RequestBody = body,
            RemoteIp = ctx.Connection.RemoteIpAddress?.ToString(),
            UserAgent = ctx.Request.Headers.UserAgent.ToString(),
            Timestamp = DateTime.UtcNow,
            DurationMs = (int)sw.ElapsedMilliseconds
        });
    }
}
