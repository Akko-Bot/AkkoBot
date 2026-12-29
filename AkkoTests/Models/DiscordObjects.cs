using DSharpPlus.Entities;
using Newtonsoft.Json;
using System.Collections.Concurrent;
using System.Reflection;

namespace AkkoTests.Models;

/// <summary>
/// Creates Discord objects the same way DSharpPlus does, as their constructors are not accessible.
/// </summary>
internal static class DiscordObjects
{
    private static readonly JsonSerializerSettings _settings = new() { ConstructorHandling = ConstructorHandling.AllowNonPublicDefaultConstructor };

    internal static DiscordUser CreateUser(ulong id, string username, string discriminator = "0", bool isBot = false)
        => Create<DiscordUser>(new { id = id.ToString(), username, discriminator, bot = isBot });

    internal static DiscordGuild CreateGuild(ulong id)
    {
        var server = Create<DiscordGuild>(new { id = id.ToString() });

        // The collection of members is null by default
        typeof(DiscordGuild)
            .GetField("_members", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(server, new ConcurrentDictionary<ulong, DiscordMember>());

        return server;
    }

    private static T Create<T>(object data)
        => JsonConvert.DeserializeObject<T>(JsonConvert.SerializeObject(data), _settings);
}
