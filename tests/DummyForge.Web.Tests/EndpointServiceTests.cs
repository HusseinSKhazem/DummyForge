using DummyForge.Web.Data;
using DummyForge.Web.Data.Entities;
using DummyForge.Web.Services;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DummyForge.Web.Tests;

public class EndpointServiceTests : IDisposable
{
    private readonly SqliteConnection _conn;
    private readonly ApplicationDbContext _db;

    public EndpointServiceTests()
    {
        _conn = new SqliteConnection("Filename=:memory:");
        _conn.Open();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_conn).Options;
        _db = new ApplicationDbContext(options);
        _db.Database.EnsureCreated();
    }

    public void Dispose() { _db.Dispose(); _conn.Dispose(); }

    private async Task<Collection> SeedCollectionAsync(string owner = "owner1")
    {
        var c = new Collection { Slug = "acme", Name = "Acme", OwnerToken = owner };
        _db.Collections.Add(c);
        await _db.SaveChangesAsync();
        return c;
    }

    [Fact]
    public async Task Create_ValidEndpoint_Succeeds()
    {
        var c = await SeedCollectionAsync();
        var svc = new EndpointService(_db);
        var r = await svc.CreateAsync(c.Id, new EndpointInput("GET", "/users", 200, "{}", "{}", 0), "owner1");
        r.IsOk.Should().BeTrue();
        r.Value!.Method.Should().Be("GET");
        r.Value.Path.Should().Be("/users");
    }

    [Fact]
    public async Task Create_DuplicateMethodPath_Fails()
    {
        var c = await SeedCollectionAsync();
        var svc = new EndpointService(_db);
        await svc.CreateAsync(c.Id, new EndpointInput("GET", "/users", 200, "{}", "{}", 0), "owner1");
        var r = await svc.CreateAsync(c.Id, new EndpointInput("GET", "/users", 200, "{}", "{}", 0), "owner1");
        r.IsOk.Should().BeFalse();
        r.Error.Should().Contain("already exists");
    }

    [Fact]
    public async Task Create_WrongOwner_Fails()
    {
        var c = await SeedCollectionAsync("realowner");
        var svc = new EndpointService(_db);
        var r = await svc.CreateAsync(c.Id, new EndpointInput("GET", "/x", 200, "{}", "{}", 0), "intruder");
        r.IsOk.Should().BeFalse();
    }

    [Fact]
    public async Task Create_PathWithoutSlash_Fails()
    {
        var c = await SeedCollectionAsync();
        var svc = new EndpointService(_db);
        var r = await svc.CreateAsync(c.Id, new EndpointInput("GET", "users", 200, "{}", "{}", 0), "owner1");
        r.IsOk.Should().BeFalse();
    }

    [Fact]
    public async Task Create_InvalidStatusCode_Fails()
    {
        var c = await SeedCollectionAsync();
        var svc = new EndpointService(_db);
        var r = await svc.CreateAsync(c.Id, new EndpointInput("GET", "/x", 700, "{}", "{}", 0), "owner1");
        r.IsOk.Should().BeFalse();
    }

    [Fact]
    public async Task Create_InvalidHeadersJson_Fails()
    {
        var c = await SeedCollectionAsync();
        var svc = new EndpointService(_db);
        var r = await svc.CreateAsync(c.Id, new EndpointInput("GET", "/x", 200, "{}", "not json", 0), "owner1");
        r.IsOk.Should().BeFalse();
    }

    [Fact]
    public async Task Update_RenamesAndSaves()
    {
        var c = await SeedCollectionAsync();
        var svc = new EndpointService(_db);
        var created = await svc.CreateAsync(c.Id, new EndpointInput("GET", "/users", 200, "{}", "{}", 0), "owner1");
        var updated = await svc.UpdateAsync(created.Value!.Id, new EndpointInput("POST", "/users", 201, "{\"x\":1}", "{}", 100), "owner1");
        updated.IsOk.Should().BeTrue();
        updated.Value!.Method.Should().Be("POST");
        updated.Value.StatusCode.Should().Be(201);
        updated.Value.LatencyMs.Should().Be(100);
    }

    [Fact]
    public async Task Delete_RemovesEndpoint()
    {
        var c = await SeedCollectionAsync();
        var svc = new EndpointService(_db);
        var created = await svc.CreateAsync(c.Id, new EndpointInput("GET", "/users", 200, "{}", "{}", 0), "owner1");
        var del = await svc.DeleteAsync(created.Value!.Id, "owner1");
        del.IsOk.Should().BeTrue();
        (await svc.ListAsync(c.Id, "owner1")).Should().BeEmpty();
    }
}
