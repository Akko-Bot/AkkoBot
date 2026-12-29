using AkkoCore.Commands.Modules.Administration.Services;
using AkkoCore.Config.Models;
using AkkoCore.Services.Database;
using AkkoCore.Services.Database.Entities;
using AkkoCore.Services.Database.Enums;
using AkkoTests.Models;
using Microsoft.Extensions.DependencyInjection;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace AkkoTests.Database;

public sealed class WarningServiceTests : IClassFixture<DatabaseFixture>
{
    private readonly DatabaseFixture _database;

    public WarningServiceTests(DatabaseFixture database)
        => _database = database;

    [DatabaseFact]
    internal async Task GetInfractionsAuthorNamesTest()
    {
        const ulong serverId = 1, userId = 10, humanId = 11, botId = 12, unknownId = 13;

        using (var scope = _database.ScopeFactory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AkkoDbContext>();

            db.GuildConfig.AddRange(new GuildConfigEntity(new BotConfig()) { GuildId = serverId }, new GuildConfigEntity(new BotConfig()) { GuildId = serverId + 1 });
            db.DiscordUsers.AddRange(
                new DiscordUserEntity(DiscordObjects.CreateUser(userId, "user")),
                new DiscordUserEntity(DiscordObjects.CreateUser(humanId, "human")),
                new DiscordUserEntity(DiscordObjects.CreateUser(botId, "bot", "1234", true))
            );
            await db.SaveChangesAsync();

            db.Warnings.AddRange(
                CreateInfraction(serverId, humanId, WarnType.Warning),
                CreateInfraction(serverId, botId, WarnType.Notice),
                CreateInfraction(serverId, unknownId, WarnType.Warning),
                CreateInfraction(serverId + 1, humanId, WarnType.Warning)
            );
            await db.SaveChangesAsync();
        }

        using var cache = _database.CreateCache();
        var service = new WarningService(_database.ScopeFactory, null, cache, null, null);
        var server = DiscordObjects.CreateGuild(serverId);
        var user = DiscordObjects.CreateUser(userId, "user");

        var infractions = await service.GetInfractionsAsync(server, user);
        var warnings = await service.GetInfractionsAsync(server, user, WarnType.Warning);

        Assert.Equal(["Unknown", "bot#1234", "human"], infractions.OrderByDescending(x => x.Item2.AuthorId).Select(x => x.Item1));
        Assert.Equal(["Unknown", "human"], warnings.OrderByDescending(x => x.Item2.AuthorId).Select(x => x.Item1));

        WarnEntity CreateInfraction(ulong guildId, ulong authorId, WarnType type)
            => new() { GuildIdFK = guildId, UserIdFK = userId, AuthorId = authorId, Type = type, WarningText = "test" };
    }
}
