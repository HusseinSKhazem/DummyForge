using DummyForge.Web.Data;
using DummyForge.Web.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DummyForge.Web.Services;

public interface ICollectionService
{
    Task<List<Collection>> ListMineAsync(string ownerToken, CancellationToken ct = default);
    Task<Collection?> GetAsync(Guid id, string ownerToken, CancellationToken ct = default);
    Task<Collection?> GetBySlugForOwnerAsync(string slug, string ownerToken, CancellationToken ct = default);
    Task<Collection?> GetBySlugPublicAsync(string slug, CancellationToken ct = default);
    Task<Result<Collection>> CreateAsync(string slug, string name, string? description, string ownerToken, CancellationToken ct = default);
    Task<Result<Collection>> RenameAsync(Guid id, string name, string? description, string ownerToken, CancellationToken ct = default);
    Task<Result> DeleteAsync(Guid id, string ownerToken, CancellationToken ct = default);
}

public class CollectionService(ApplicationDbContext db) : ICollectionService
{
    public async Task<List<Collection>> ListMineAsync(string ownerToken, CancellationToken ct = default) =>
        await db.Collections
            .Where(c => c.OwnerToken == ownerToken && c.DeletedAt == null)
            .OrderBy(c => c.Name)
            .ToListAsync(ct);

    public async Task<Collection?> GetAsync(Guid id, string ownerToken, CancellationToken ct = default) =>
        await db.Collections
            .FirstOrDefaultAsync(c => c.Id == id && c.OwnerToken == ownerToken && c.DeletedAt == null, ct);

    public async Task<Collection?> GetBySlugForOwnerAsync(string slug, string ownerToken, CancellationToken ct = default)
    {
        var s = SlugValidator.Normalize(slug);
        return await db.Collections
            .FirstOrDefaultAsync(c => c.Slug == s && c.OwnerToken == ownerToken && c.DeletedAt == null, ct);
    }

    public async Task<Collection?> GetBySlugPublicAsync(string slug, CancellationToken ct = default)
    {
        var s = SlugValidator.Normalize(slug);
        return await db.Collections
            .FirstOrDefaultAsync(c => c.Slug == s && c.DeletedAt == null, ct);
    }

    public async Task<Result<Collection>> CreateAsync(string slug, string name, string? description, string ownerToken, CancellationToken ct = default)
    {
        var slugCheck = SlugValidator.Validate(slug);
        if (!slugCheck.IsOk) return Result<Collection>.Fail(slugCheck.Error!);
        if (string.IsNullOrWhiteSpace(name))
            return Result<Collection>.Fail("Name is required.");
        if (name.Length > 120)
            return Result<Collection>.Fail("Name must be 120 characters or fewer.");

        var normalized = SlugValidator.Normalize(slug);
        if (await db.Collections.AnyAsync(c => c.Slug == normalized, ct))
            return Result<Collection>.Fail($"The slug '{normalized}' is already taken.");

        var c = new Collection
        {
            Slug = normalized,
            Name = name.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            OwnerToken = ownerToken
        };
        db.Collections.Add(c);
        await db.SaveChangesAsync(ct);
        return Result<Collection>.Ok(c);
    }

    public async Task<Result<Collection>> RenameAsync(Guid id, string name, string? description, string ownerToken, CancellationToken ct = default)
    {
        var c = await GetAsync(id, ownerToken, ct);
        if (c is null) return Result<Collection>.Fail("Collection not found.");
        if (string.IsNullOrWhiteSpace(name))
            return Result<Collection>.Fail("Name is required.");
        if (name.Length > 120)
            return Result<Collection>.Fail("Name must be 120 characters or fewer.");
        c.Name = name.Trim();
        c.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        c.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Result<Collection>.Ok(c);
    }

    public async Task<Result> DeleteAsync(Guid id, string ownerToken, CancellationToken ct = default)
    {
        var c = await GetAsync(id, ownerToken, ct);
        if (c is null) return Result.Fail("Collection not found.");
        c.DeletedAt = DateTime.UtcNow;
        c.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Result.Ok();
    }
}
