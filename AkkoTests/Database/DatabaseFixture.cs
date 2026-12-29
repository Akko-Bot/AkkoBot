using AkkoCore.Services.Caching;
using AkkoCore.Services.Database;
using LinqToDB.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using System;
using System.Threading.Tasks;
using Xunit;

namespace AkkoTests.Database;

/// <summary>
/// Provides a temporary database with all migrations applied.
/// </summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    private ServiceProvider _services;

    internal IServiceScopeFactory ScopeFactory
        => _services.GetRequiredService<IServiceScopeFactory>();

    public async Task InitializeAsync()
    {
        // The fixture is created even if all tests are skipped
        if (string.IsNullOrWhiteSpace(DatabaseFactAttribute.ConnectionString))
            return;

        LinqToDBForEFTools.Initialize();

        // Never use the database from the connection string, as it may contain real data
        var connectionString = new NpgsqlConnectionStringBuilder(DatabaseFactAttribute.ConnectionString)
        {
            Database = "akkobot_test_" + Guid.NewGuid().ToString("N")
        };

        _services = new ServiceCollection()
            .AddDbContextPool<AkkoDbContext>(options =>
                options.UseSnakeCaseNamingConvention()
                    .UseNpgsql(connectionString.ConnectionString, x => x.MigrationsAssembly("AkkoBot"))
                    .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
            )
            .BuildServiceProvider();

        await using var scope = _services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AkkoDbContext>().Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        if (_services is null)
            return;

        await using (var scope = _services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<AkkoDbContext>().Database.EnsureDeletedAsync();

        await _services.DisposeAsync();
    }

    /// <summary>
    /// Creates a cache with the data currently stored in the database.
    /// </summary>
    internal AkkoDbCache CreateCache()
        => new(ScopeFactory, null);
}
