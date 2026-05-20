using DummyForge.Web.Data;
using DummyForge.Web.Services;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DummyForge.Web.Tests;

public class CollectionServiceTests : IDisposable
{
    private readonly SqliteConnection _conn;
    private readonly ApplicationDbContext _db;

    public CollectionServiceTests()
    {
        _conn = new SqliteConnection("Filename=:memory:");
        _conn.Open();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_conn).Options;
        _db = new ApplicationDbContext(options);
        _db.Database.EnsureCreated();
    }

    public void Dispose() { _db.Dispose(); _conn.Dispose(); }

    [Fact]
    public async Task Create_ValidSlug_Succeeds()
    {
        var svc = new CollectionService(_db);
        var r = await svc.CreateAsync("acme", "Acme Inc", null, "owner1");
        r.IsOk.Should().BeTrue();
        r.Value!.Slug.Should().Be("acme");
    }

    [Fact]
    public async Task Create_DuplicateSlug_Fails()
    {
        var svc = new CollectionService(_db);
        await svc.CreateAsync("acme", "Acme", null, "owner1");
        var r = await svc.CreateAsync("AcMe", "Acme 2", null, "owner2");
        r.IsOk.Should().BeFalse();
        r.Error.Should().Contain("already taken");
    }

    [Fact]
    public async Task Create_ReservedSlug_Fails()
    {
        var svc = new CollectionService(_db);
        var r = await svc.CreateAsync("admin", "Admin", null, "owner1");
        r.IsOk.Should().BeFalse();
    }

    [Fact]
    public async Task ListMine_OnlyReturnsOwn()
    {
        var svc = new CollectionService(_db);
        await svc.CreateAsync("acme", "Acme", null, "owner1");
        await svc.CreateAsync("other", "Other", null, "owner2");
        (await svc.ListMineAsync("owner1")).Should().HaveCount(1);
    }

    [Fact]
    public async Task Delete_SoftDeletes()
    {
        var svc = new CollectionService(_db);
        var created = await svc.CreateAsync("acme", "Acme", null, "owner1");
        var r = await svc.DeleteAsync(created.Value!.Id, "owner1");
        r.IsOk.Should().BeTrue();
        (await svc.GetAsync(created.Value.Id, "owner1")).Should().BeNull();
        (await svc.GetBySlugPublicAsync("acme")).Should().BeNull();
    }

    [Fact]
    public async Task Rename_UpdatesNameOnly()
    {
        var svc = new CollectionService(_db);
        var created = await svc.CreateAsync("acme", "Acme", null, "owner1");
        var r = await svc.RenameAsync(created.Value!.Id, "Acme v2", "new desc", "owner1");
        r.IsOk.Should().BeTrue();
        r.Value!.Name.Should().Be("Acme v2");
        r.Value.Slug.Should().Be("acme");
        r.Value.Description.Should().Be("new desc");
    }
}
