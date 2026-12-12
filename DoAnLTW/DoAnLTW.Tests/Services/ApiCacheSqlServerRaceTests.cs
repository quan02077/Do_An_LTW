using System.Text;
using DoAnLTW.Data;
using DoAnLTW.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DoAnLTW.Tests.Services;

public class ApiCacheSqlServerRaceTests
{
    private static async Task WithTempDatabaseAsync(Func<DbContextOptions<DbContext_TuiXach>, Task> testBody)
    {
        var master = Environment.GetEnvironmentVariable("BASAU_TEST_SQLSERVER_MASTER")!;
        var database = "BaSau_ApiCacheRace_" + Guid.NewGuid().ToString("N");
        var builder = new SqlConnectionStringBuilder(master) { InitialCatalog = database, TrustServerCertificate = true };
        var options = new DbContextOptionsBuilder<DbContext_TuiXach>().UseSqlServer(builder.ConnectionString).Options;

        try
        {
            await using (var setup = new DbContext_TuiXach(options))
            {
                await setup.Database.EnsureCreatedAsync();
            }

            await testBody(options);
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await using var connection = new SqlConnection(
                new SqlConnectionStringBuilder(master) { InitialCatalog = "master", TrustServerCertificate = true }.ConnectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = $"IF DB_ID(N'{database}') IS NOT NULL BEGIN ALTER DATABASE [{database}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{database}]; END";
            await command.ExecuteNonQueryAsync();
        }
    }

    [SqlServerFact]
    public async Task SingleFlight_And_CrossInstanceUniqueKeyRace_OnRealSqlServer()
    {
        await WithTempDatabaseAsync(async options =>
        {
            var services = new ServiceCollection();
            services.AddDbContext<DbContext_TuiXach>(o => o.UseSqlServer(
                ((Microsoft.EntityFrameworkCore.SqlServer.Infrastructure.Internal.SqlServerOptionsExtension)
                    options.Extensions.First(e => e.GetType().Name.Contains("SqlServer"))).ConnectionString!));
            using var provider = services.BuildServiceProvider();
            var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

            // Part 1: Single-flight inside one service instance across 5 rounds x 16 concurrent callers
            var singleService = new ApiCacheService(
                scopeFactory, TimeProvider.System, Options.Create(new ApiCacheOptions()), NullLogger<ApiCacheService>.Instance);

            for (var round = 0; round < 5; round++)
            {
                var key = $"sql:sf:{round}";
                var fetchCount = 0;
                var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

                var tasks = Enumerable.Range(0, 16).Select(_ => Task.Run(() =>
                    singleService.GetOrFetchAsync(key, ApiCacheSources.OsmTile, TimeSpan.FromMinutes(30), async ct =>
                    {
                        Interlocked.Increment(ref fetchCount);
                        await gate.Task.WaitAsync(ct);
                        return new ApiCacheFetchResult(Encoding.UTF8.GetBytes($"val-{round}"), "image/png");
                    }))).ToArray();

                await Task.Delay(40);
                gate.SetResult();
                var results = await Task.WhenAll(tasks);

                Assert.Equal(1, fetchCount);
                Assert.All(results, r => Assert.Equal($"val-{round}", Encoding.UTF8.GetString(r!.Data)));
            }

            // Part 2: Cross-instance unique index race (4 separate ApiCacheService instances without shared in-process lock)
            for (var round = 0; round < 5; round++)
            {
                var key = $"sql:unique:{round}";
                var instances = Enumerable.Range(0, 4).Select(_ => new ApiCacheService(
                    scopeFactory, TimeProvider.System, Options.Create(new ApiCacheOptions()), NullLogger<ApiCacheService>.Instance)).ToArray();

                var ready = new CountdownEvent(instances.Length);
                var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

                var raceTasks = instances.Select((svc, idx) => Task.Run(() =>
                    svc.GetOrFetchAsync(key, ApiCacheSources.Nominatim, TimeSpan.FromMinutes(30), async ct =>
                    {
                        ready.Signal();
                        await start.Task.WaitAsync(ct);
                        return new ApiCacheFetchResult(Encoding.UTF8.GetBytes($"winner-{round}-{idx}"), "application/json");
                    }))).ToArray();

                Assert.True(ready.Wait(TimeSpan.FromSeconds(5)));
                start.SetResult();

                var raceResults = await Task.WhenAll(raceTasks);
                Assert.All(raceResults, r => Assert.NotNull(r));

                await using var verify = new DbContext_TuiXach(options);
                var rows = await verify.ApiCaches.Where(x => x.Khoa == key).ToListAsync();
                Assert.Single(rows);
            }

            // Part 3: Concurrent CleanupExpiredAsync on real SQL Server
            var cleanupTasks = Enumerable.Range(0, 6).Select(_ => singleService.CleanupExpiredAsync()).ToArray();
            var removedCounts = await Task.WhenAll(cleanupTasks);
            Assert.All(removedCounts, c => Assert.True(c >= 0));
        });
    }
}
