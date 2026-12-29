using DSharpPlus.Entities;

namespace AkkoCore.Extensions;

public static class DiscordUserExt
{
    /// <summary>
    /// Gets the name this user should be displayed as.
    /// </summary>
    /// <param name="user">This Discord user.</param>
    /// <remarks>Only bots and webhooks have discriminators.</remarks>
    /// <returns>"Username" for humans, "Username#1234" for bots, and "Username#0000" for webhooks.</returns>
    public static string GetFullname(this DiscordUser user)
    {
        return (user.IsBot || user.Discriminator is "0000")
            ? $"{user.Username}#{user.Discriminator ?? "0000"}"
            : user.Username;
    }
}
