using System.Text.Json;
using DummyForge.Web.Data;
using DummyForge.Web.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DummyForge.Web.Services;

public record EndpointInput(
    string Method,
    string Path,
    int StatusCode,
    string ResponseBody,
    string ResponseHeaders,
    int LatencyMs,
    bool UseAiResponse = false,
    string? AiHint = null,
    string ScenarioMode = "none");

public interface IEndpointService
{
    Task<List<MockEndpoint>> ListAsync(Guid collectionId, string ownerToken, CancellationToken ct = default);
    Task<List<MockEndpoint>> ListPublicAsync(Guid collectionId, CancellationToken ct = default);
    Task<MockEndpoint?> GetAsync(Guid id, string ownerToken, CancellationToken ct = default);
    Task<Result<MockEndpoint>> CreateAsync(Guid collectionId, EndpointInput input, string ownerToken, CancellationToken ct = default);
    Task<Result<MockEndpoint>> UpdateAsync(Guid id, EndpointInput input, string ownerToken, CancellationToken ct = default);
    Task<Result> DeleteAsync(Guid id, string ownerToken, CancellationToken ct = default);
}

public class EndpointService(ApplicationDbContext db) : IEndpointService
{
    public async Task<List<MockEndpoint>> ListAsync(Guid collectionId, string ownerToken, CancellationToken ct = default)
    {
        var owns = await db.Collections.AnyAsync(c => c.Id == collectionId && c.OwnerToken == ownerToken && c.DeletedAt == null, ct);
        if (!owns) return [];
        return await db.Endpoints
            .Where(e => e.CollectionId == collectionId)
            .OrderBy(e => e.Path)
            .ThenBy(e => e.Method)
            .ToListAsync(ct);
    }

    public async Task<List<MockEndpoint>> ListPublicAsync(Guid collectionId, CancellationToken ct = default) =>
        await db.Endpoints
            .Where(e => e.CollectionId == collectionId)
            .ToListAsync(ct);

    public async Task<MockEndpoint?> GetAsync(Guid id, string ownerToken, CancellationToken ct = default)
    {
        var e = await db.Endpoints.Include(x => x.Collection).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null || e.Collection is null) return null;
        if (e.Collection.OwnerToken != ownerToken || e.Collection.DeletedAt != null) return null;
        return e;
    }

    public async Task<Result<MockEndpoint>> CreateAsync(Guid collectionId, EndpointInput input, string ownerToken, CancellationToken ct = default)
    {
        var c = await db.Collections.FirstOrDefaultAsync(x => x.Id == collectionId && x.OwnerToken == ownerToken && x.DeletedAt == null, ct);
        if (c is null) return Result<MockEndpoint>.Fail("Collection not found.");

        var validated = ValidateInput(input);
        if (!validated.IsOk) return Result<MockEndpoint>.Fail(validated.Error!);

        var method = HttpVerbs.Normalize(input.Method);
        var path = NormalizePath(input.Path);

        if (await db.Endpoints.AnyAsync(e => e.CollectionId == collectionId && e.Method == method && e.Path == path, ct))
            return Result<MockEndpoint>.Fail($"An endpoint already exists for {method} {path} in this collection.");

        var e = new MockEndpoint
        {
            CollectionId = collectionId,
            Method = method,
            Path = path,
            StatusCode = input.StatusCode,
            ResponseBody = input.ResponseBody ?? "",
            ResponseHeaders = string.IsNullOrWhiteSpace(input.ResponseHeaders) ? "{\"Content-Type\":\"application/json\"}" : input.ResponseHeaders,
            LatencyMs = input.LatencyMs,
            UseAiResponse = input.UseAiResponse,
            AiHint = input.AiHint,
            ScenarioMode = input.ScenarioMode
        };
        db.Endpoints.Add(e);
        c.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Result<MockEndpoint>.Ok(e);
    }

    public async Task<Result<MockEndpoint>> UpdateAsync(Guid id, EndpointInput input, string ownerToken, CancellationToken ct = default)
    {
        var e = await GetAsync(id, ownerToken, ct);
        if (e is null) return Result<MockEndpoint>.Fail("Endpoint not found.");

        var validated = ValidateInput(input);
        if (!validated.IsOk) return Result<MockEndpoint>.Fail(validated.Error!);

        var method = HttpVerbs.Normalize(input.Method);
        var path = NormalizePath(input.Path);

        if (await db.Endpoints.AnyAsync(x => x.Id != id && x.CollectionId == e.CollectionId && x.Method == method && x.Path == path, ct))
            return Result<MockEndpoint>.Fail($"Another endpoint already exists for {method} {path} in this collection.");

        e.Method = method;
        e.Path = path;
        e.StatusCode = input.StatusCode;
        e.ResponseBody = input.ResponseBody ?? "";
        e.ResponseHeaders = string.IsNullOrWhiteSpace(input.ResponseHeaders) ? "{\"Content-Type\":\"application/json\"}" : input.ResponseHeaders;
        e.LatencyMs = input.LatencyMs;
        e.UseAiResponse = input.UseAiResponse;
        e.AiHint = input.AiHint;
        e.ScenarioMode = input.ScenarioMode;
        e.UpdatedAt = DateTime.UtcNow;
        if (e.Collection is not null) e.Collection.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Result<MockEndpoint>.Ok(e);
    }

    public async Task<Result> DeleteAsync(Guid id, string ownerToken, CancellationToken ct = default)
    {
        var e = await GetAsync(id, ownerToken, ct);
        if (e is null) return Result.Fail("Endpoint not found.");
        db.Endpoints.Remove(e);
        await db.SaveChangesAsync(ct);
        return Result.Ok();
    }

    private static Result ValidateInput(EndpointInput input)
    {
        if (!HttpVerbs.IsValid(input.Method))
            return Result.Fail("Invalid HTTP method.");
        if (string.IsNullOrWhiteSpace(input.Path))
            return Result.Fail("Path is required.");
        if (!input.Path.StartsWith('/'))
            return Result.Fail("Path must start with '/'.");
        if (input.Path.Length > 500)
            return Result.Fail("Path is too long.");
        if (input.Path.Contains("//"))
            return Result.Fail("Path may not contain '//'.");
        if (input.StatusCode < 100 || input.StatusCode > 599)
            return Result.Fail("Status code must be between 100 and 599.");
        if (input.LatencyMs < 0 || input.LatencyMs > 10000)
            return Result.Fail("Latency must be between 0 and 10000 ms.");

        if (!string.IsNullOrWhiteSpace(input.ResponseHeaders))
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(input.ResponseHeaders);
                if (parsed is null) return Result.Fail("Response headers must be a JSON object.");
            }
            catch (JsonException)
            {
                return Result.Fail("Response headers must be a valid JSON object of strings.");
            }
        }
        return Result.Ok();
    }

    private static string NormalizePath(string path)
    {
        var p = path.Trim();
        if (!p.StartsWith('/')) p = "/" + p;
        if (p.Length > 1 && p.EndsWith('/')) p = p.TrimEnd('/');
        return p;
    }
}
