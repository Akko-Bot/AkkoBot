using AkkoCore.Extensions;
using AkkoCore.Services.Database.Entities;
using DSharpPlus.Entities;
using Newtonsoft.Json;
using Xunit;

namespace AkkoTests.Core.Extensions;

public sealed class DiscordUserExtTests
{
    [Theory]
    [InlineData("human", "0", false, "human")]          // Current human
    [InlineData("human", "1234", false, "human")]       // Human whose account still has a discriminator
    [InlineData("human", null, false, "human")]
    [InlineData("bot", "1234", true, "bot#1234")]
    [InlineData("webhook", "0000", true, "webhook#0000")]
    [InlineData("webhook", "0000", false, "webhook#0000")]
    [InlineData("webhook", null, true, "webhook#0000")]
    internal void GetFullnameTest(string username, string discriminator, bool isBot, string expected)
        => Assert.Equal(expected, CreateUser(username, discriminator, isBot).GetFullname());

    [Theory]
    [InlineData("human", "0", "human")]
    [InlineData("human", null, "human")]
    [InlineData("bot", "1234", "bot#1234")]
    [InlineData("webhook", "0000", "webhook#0000")]
    internal void StoredUserFullNameTest(string username, string discriminator, string expected)
        => Assert.Equal(expected, new DiscordUserEntity() { Username = username, Discriminator = discriminator }.FullName);

    [Theory]
    [InlineData("name", "0", false)]
    [InlineData("name", "1234", true)]
    [InlineData("other", "0", true)]
    internal void OutdatedStoredUserTest(string username, string discriminator, bool isOutdated)
    {
        var user = CreateUser("name", "0", false);
        var dbUser = new DiscordUserEntity() { Username = username, Discriminator = discriminator };

        Assert.Equal(isOutdated, dbUser.IsOutdated(user));

        dbUser.UpdateName(user);

        Assert.False(dbUser.IsOutdated(user));
        Assert.Equal("name", dbUser.FullName);
    }

    /// <summary>
    /// Creates a user the same way DSharpPlus does, as its constructor is not accessible.
    /// </summary>
    private static DiscordUser CreateUser(string username, string discriminator, bool isBot)
    {
        return JsonConvert.DeserializeObject<DiscordUser>(
            JsonConvert.SerializeObject(new { id = "1", username, discriminator, bot = isBot }),
            new JsonSerializerSettings() { ConstructorHandling = ConstructorHandling.AllowNonPublicDefaultConstructor }
        );
    }
}
