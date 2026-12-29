using AkkoCore.Commands.Modules.Administration.Services;
using AkkoCore.Services.Database;
using AkkoTests.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace AkkoTests.Database;

public sealed class DiscordUserServiceTests : IClassFixture<DatabaseFixture>
{
    private readonly DatabaseFixture _database;

    public DiscordUserServiceTests(DatabaseFixture database)
        => _database = database;

    [DatabaseFact]
    internal async Task NewUsersAreInsertedTest()
    {
        using var cache = _database.CreateCache();
        var service = new DiscordUserService(_database.ScopeFactory, cache);

        Assert.Equal((2, 0), await service.SaveUsersAsync([DiscordObjects.CreateUser(100, "human"), DiscordObjects.CreateUser(101, "bot", "1234", true)]));
        Assert.Equal("human", GetStoredName(100));
        Assert.Equal("bot#1234", GetStoredName(101));
        Assert.Equal("bot#1234", cache.Users[101].FullName);
    }

    [DatabaseFact]
    internal async Task UsersInsertedInTheSameSessionAreUpdatedTest()
    {
        using var cache = _database.CreateCache();
        var service = new DiscordUserService(_database.ScopeFactory, cache);

        Assert.Equal((1, 0), await service.SaveUsersAsync([DiscordObjects.CreateUser(200, "old", "1234")]));

        // Only the discriminator is different
        Assert.Equal((0, 1), await service.SaveUsersAsync([DiscordObjects.CreateUser(200, "old")]));
        Assert.Equal("old", GetStoredName(200));

        // Only the username is different
        Assert.Equal((0, 1), await service.SaveUsersAsync([DiscordObjects.CreateUser(200, "new")]));
        Assert.Equal("new", GetStoredName(200));
        Assert.Equal("new", cache.Users[200].FullName);
    }

    [DatabaseFact]
    internal async Task UnchangedUsersAreNotUpdatedTest()
    {
        using var cache = _database.CreateCache();
        var service = new DiscordUserService(_database.ScopeFactory, cache);
        var user = DiscordObjects.CreateUser(300, "human");

        Assert.Equal((1, 0), await service.SaveUsersAsync([user]));
        Assert.Equal((0, 0), await service.SaveUsersAsync([user]));
    }

    private string GetStoredName(ulong userId)
    {
        using var scope = _database.ScopeFactory.CreateScope();

        return scope.ServiceProvider.GetRequiredService<AkkoDbContext>().DiscordUsers
            .AsNoTracking()
            .Single(x => x.UserId == userId)
            .FullName;
    }
}
