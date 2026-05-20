using DummyForge.Web.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DummyForge.Web.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Collection> Collections => Set<Collection>();
    public DbSet<MockEndpoint> Endpoints => Set<MockEndpoint>();
    public DbSet<HitLog> HitLogs => Set<HitLog>();
    public DbSet<EndpointScenario> Scenarios => Set<EndpointScenario>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Collection>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Slug).HasMaxLength(40).IsRequired();
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500);
            e.Property(x => x.OwnerToken).HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasIndex(x => x.OwnerToken);
            e.HasMany(x => x.Endpoints)
                .WithOne(x => x.Collection!)
                .HasForeignKey(x => x.CollectionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<MockEndpoint>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Method).HasMaxLength(10).IsRequired();
            e.Property(x => x.Path).HasMaxLength(500).IsRequired();
            e.Property(x => x.ScenarioMode).HasMaxLength(20).HasDefaultValue("none").IsRequired();
            e.HasIndex(x => new { x.CollectionId, x.Method, x.Path }).IsUnique();
            e.HasMany(x => x.Scenarios)
                .WithOne(x => x.Endpoint!)
                .HasForeignKey(x => x.EndpointId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<EndpointScenario>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Label).HasMaxLength(100);
            e.HasIndex(x => new { x.EndpointId, x.Order });
        });

        b.Entity<HitLog>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Method).HasMaxLength(10);
            e.Property(x => x.Path).HasMaxLength(2000);
            e.Property(x => x.RemoteIp).HasMaxLength(64);
            e.Property(x => x.UserAgent).HasMaxLength(500);
            e.HasIndex(x => x.Timestamp);
            e.HasIndex(x => new { x.CollectionId, x.Timestamp });
            e.HasIndex(x => new { x.EndpointId, x.Timestamp });
        });
    }
}
