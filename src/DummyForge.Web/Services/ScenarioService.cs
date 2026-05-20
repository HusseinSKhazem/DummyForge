using System.Collections.Concurrent;
using DummyForge.Web.Data;
using DummyForge.Web.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DummyForge.Web.Services;

public record ScenarioInput(string? Label, int StatusCode, string? ResponseBody, int Order);

// ── Service (scoped — DB access) ────────────────────────────────────────────

public interface IScenarioService
{
    Task<List<EndpointScenario>> ListAsync(Guid endpointId, string ownerToken, CancellationToken ct = default);
    Task<List<EndpointScenario>> ListPublicAsync(Guid endpointId, CancellationToken ct = default);
    Task<Result<EndpointScenario>> CreateAsync(Guid endpointId, ScenarioInput input, string ownerToken, CancellationToken ct = default);
    Task<Result<EndpointScenario>> UpdateAsync(Guid scenarioId, ScenarioInput input, string ownerToken, CancellationToken ct = default);
    Task<Result> DeleteAsync(Guid scenarioId, string ownerToken, CancellationToken ct = default);
}

public class ScenarioService(ApplicationDbContext db) : IScenarioService
{
    public async Task<List<EndpointScenario>> ListAsync(Guid endpointId, string ownerToken, CancellationToken ct = default)
    {
        var owns = await db.Endpoints
            .Include(e => e.Collection)
            .AnyAsync(e => e.Id == endpointId
                && e.Collection!.OwnerToken == ownerToken
                && e.Collection.DeletedAt == null, ct);
        if (!owns) return [];

        return await db.Scenarios
            .Where(s => s.EndpointId == endpointId)
            .OrderBy(s => s.Order)
            .ToListAsync(ct);
    }

    public async Task<List<EndpointScenario>> ListPublicAsync(Guid endpointId, CancellationToken ct = default) =>
        await db.Scenarios
            .Where(s => s.EndpointId == endpointId)
            .OrderBy(s => s.Order)
            .ToListAsync(ct);

    public async Task<Result<EndpointScenario>> CreateAsync(Guid endpointId, ScenarioInput input, string ownerToken, CancellationToken ct = default)
    {
        var owns = await db.Endpoints
            .Include(e => e.Collection)
            .AnyAsync(e => e.Id == endpointId
                && e.Collection!.OwnerToken == ownerToken
                && e.Collection.DeletedAt == null, ct);
        if (!owns) return Result<EndpointScenario>.Fail("Endpoint not found.");
        if (input.StatusCode < 100 || input.StatusCode > 599)
            return Result<EndpointScenario>.Fail("Status code must be 100–599.");

        var s = new EndpointScenario
        {
            EndpointId = endpointId,
            Order = input.Order,
            Label = input.Label?.Trim(),
            StatusCode = input.StatusCode,
            ResponseBody = input.ResponseBody
        };
        db.Scenarios.Add(s);
        await db.SaveChangesAsync(ct);
        return Result<EndpointScenario>.Ok(s);
    }

    public async Task<Result<EndpointScenario>> UpdateAsync(Guid scenarioId, ScenarioInput input, string ownerToken, CancellationToken ct = default)
    {
        var s = await db.Scenarios
            .Include(x => x.Endpoint!.Collection)
            .FirstOrDefaultAsync(x => x.Id == scenarioId, ct);

        if (s is null
            || s.Endpoint?.Collection?.OwnerToken != ownerToken
            || s.Endpoint.Collection.DeletedAt != null)
            return Result<EndpointScenario>.Fail("Scenario not found.");

        if (input.StatusCode < 100 || input.StatusCode > 599)
            return Result<EndpointScenario>.Fail("Status code must be 100–599.");

        s.Label = input.Label?.Trim();
        s.StatusCode = input.StatusCode;
        s.ResponseBody = input.ResponseBody;
        s.Order = input.Order;
        await db.SaveChangesAsync(ct);
        return Result<EndpointScenario>.Ok(s);
    }

    public async Task<Result> DeleteAsync(Guid scenarioId, string ownerToken, CancellationToken ct = default)
    {
        var s = await db.Scenarios
            .Include(x => x.Endpoint!.Collection)
            .FirstOrDefaultAsync(x => x.Id == scenarioId, ct);

        if (s is null
            || s.Endpoint?.Collection?.OwnerToken != ownerToken
            || s.Endpoint.Collection.DeletedAt != null)
            return Result.Fail("Scenario not found.");

        db.Scenarios.Remove(s);
        await db.SaveChangesAsync(ct);
        return Result.Ok();
    }
}

// ── Router (singleton — in-memory round-robin counters) ─────────────────────

public interface IScenarioRouter
{
    EndpointScenario Pick(Guid endpointId, string mode, IList<EndpointScenario> scenarios);
}

public sealed class ScenarioRouter : IScenarioRouter
{
    // Raw ever-increasing counter — apply % count at pick time so list resizes are handled gracefully
    private readonly ConcurrentDictionary<Guid, long> _counters = new();

    public EndpointScenario Pick(Guid endpointId, string mode, IList<EndpointScenario> scenarios)
    {
        if (mode == "random")
            return scenarios[Random.Shared.Next(scenarios.Count)];

        // round-robin: increment and wrap
        var raw = _counters.AddOrUpdate(endpointId, 0L, (_, old) => old + 1L);
        return scenarios[(int)(raw % scenarios.Count)];
    }
}
