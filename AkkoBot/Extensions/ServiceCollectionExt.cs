using AkkoBot.Core.Config.Models;
using AkkoBot.Core.Logging;
using AkkoBot.Discord.Events.Logging.Abstractions;
using DSharpPlus;
using DSharpPlus.Commands;
using DSharpPlus.Extensions;
using DSharpPlus.Net;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace AkkoBot.Extensions;

/// <summary>
/// Contains extension methods for <see cref="IServiceCollection"/>.
/// </summary>
public static class ServiceCollectionExt
{
    /// <summary>
    /// Registers the Discord client and the bot commands.
    /// </summary>
    /// <param name="services">This service collection.</param>
    /// <remarks>
    /// Requires <see cref="Credentials"/>, <see cref="BotConfig"/>, and <see cref="ICommandLogger"/> to be registered.
    /// </remarks>
    /// <returns>This service collection.</returns>
    public static IServiceCollection AddDiscordBot(this IServiceCollection services)
    {
        // The credentials are only available when the container is built, so the token is set afterwards.
        services.AddShardedDiscordClient(string.Empty, DiscordIntents.All)
            .AddOptions<TokenContainer>()
            .Configure<Credentials>((container, creds) => container.GetToken = () => creds.Token);

        // The default loggers write several lines for every request, even for the ones that succeed.
        services.AddHttpClient("DSharpPlus.Rest.HttpClient")
            .RemoveAllLoggers()
            .AddLogger<FailedRequestLogger>();

        // DSharpPlus shares the default IMemoryCache with other features that don't define the size
        // of their entries, so the size limit can only be applied to a cache used just for messages.
        services.AddSingleton<IMessageCacheProvider>(ioc =>
            new MessageCache(
                new MemoryCache(new MemoryCacheOptions() { SizeLimit = ioc.GetRequiredService<BotConfig>().MessageSizeCache }),
                ioc.GetRequiredService<IOptions<DiscordConfiguration>>()
            )
        );

        services.TryAddSingleton(TimeProvider.System);

        return services.AddCommandsExtension(
            (ioc, cmdsExtension) =>
            {
                var cmdLogger = ioc.GetRequiredService<ICommandLogger>();

                cmdsExtension.CommandExecuted += cmdLogger.LogSuccessAsync;
                cmdsExtension.CommandErrored += cmdLogger.LogErrorAsync;
                cmdsExtension.AddCommands(typeof(ServiceCollectionExt).Assembly);
            },
            ioc => new CommandsConfiguration()
            {
                DebugGuildId = ioc.GetRequiredService<BotConfig>().DebugGuildId,
                UseDefaultCommandErrorHandler = true
            }
        );
    }
}
