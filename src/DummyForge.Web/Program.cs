using DummyForge.Web.Components;
using DummyForge.Web.Data;
using DummyForge.Web.HostedServices;
using DummyForge.Web.Middleware;
using DummyForge.Web.Services;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace DummyForge.Web;

public class Program
{
    public static void Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .Enrich.FromLogContext()
            .WriteTo.Console()
            .CreateLogger();

        try
        {
            var builder = WebApplication.CreateBuilder(args);
            builder.Host.UseSerilog();

            var dbPath = builder.Configuration.GetConnectionString("Default")
                ?? $"Data Source={Path.Combine(builder.Environment.ContentRootPath, "dummyforge.db")}";

            builder.Services.AddDbContextFactory<ApplicationDbContext>(o =>
            {
                o.UseSqlite(dbPath);
                // Suppress pending-model-changes check — migrations are hand-authored
                o.ConfigureWarnings(w => w.Ignore(
                    Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
            });
            builder.Services.AddScoped(sp => sp.GetRequiredService<IDbContextFactory<ApplicationDbContext>>().CreateDbContext());
            builder.Services.AddScoped<OwnerContext>();
            builder.Services.AddScoped<ICollectionService, CollectionService>();
            builder.Services.AddScoped<IEndpointService, EndpointService>();
            builder.Services.AddScoped<IScenarioService, ScenarioService>();
            builder.Services.AddSingleton<IMockResolver, MockResolver>();
            builder.Services.AddSingleton<IScenarioRouter, ScenarioRouter>();
            builder.Services.AddSingleton<IHitLogger, HitLogger>();
            builder.Services.AddSingleton<IAiResponseService, AiResponseService>();
            builder.Services.AddScoped<ToastService>();
            builder.Services.AddScoped<DashboardState>();
            builder.Services.AddHostedService<HitLogDrainService>();
            builder.Services.AddHostedService<HitLogRetentionService>();

            builder.Services.AddRazorComponents()
                .AddInteractiveServerComponents();

            var app = builder.Build();

            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                db.Database.Migrate();
            }

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/error");
                app.UseHsts();
            }

            app.UseStaticFiles();
            app.UseRouting();
            app.UseAntiforgery();
            app.UseMiddleware<OwnerCookieMiddleware>();

            app.MapStaticAssets();
            app.MapRazorComponents<App>()
                .AddInteractiveServerRenderMode();

            app.MapMockServing();

            app.Run();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Application terminated unexpectedly");
            throw;
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }
}
