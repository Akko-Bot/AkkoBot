using AkkoCog.DangerousCommands.DangerousCommands.Services;
using System.Threading.Tasks;
using Xunit;

namespace AkkoTests.Database;

public sealed class QueryServiceTests : IClassFixture<DatabaseFixture>
{
    private readonly DatabaseFixture _database;

    public QueryServiceTests(DatabaseFixture database)
        => _database = database;

    [DatabaseFact]
    internal async Task ArraysWithNullValuesTest()
    {
        var result = await new QueryService(_database.ScopeFactory)
            .RunSelectQueryAsync("SELECT ARRAY[1, NULL, 3], ARRAY['a', NULL], ARRAY[1, 2], '{}'::int[], NULL::int[]");

        Assert.Equal([["{1, NULL, 3}", "{a, NULL}", "{1, 2}", "{}", ""]], result.Rows);
    }

    [DatabaseFact]
    internal async Task RowCountTest()
    {
        var service = new QueryService(_database.ScopeFactory);

        Assert.Empty((await service.RunSelectQueryAsync("SELECT 1 WHERE false")).Rows);
        Assert.Equal(3, (await service.RunSelectQueryAsync("SELECT 'a' || chr(10) || 'b' FROM generate_series(1, 3)")).Rows.Count);
    }
}
