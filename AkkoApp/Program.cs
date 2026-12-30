using AkkoBot.Common;
using AkkoBot.Core;
using AkkoBot.Core.Config.Abstractions;
using AkkoBot.Core.Config.Models;
using AkkoBot.Core.Services.Abstractions;
using AkkoBot.Extensions;
using Kotz.DependencyInjection.Extensions;
using Serilog;

namespace AkkoApp;

/// <summary>
/// The entry point of the application.
/// </summary>
internal sealed class Program
{
    private static async Task Main(string[] args)
    {
        IBotLifetime lifetime;

        // A host can't be started twice, so a new one is created every time the bot restarts.
        do
        {
            using var host = CreateHost(args);
            lifetime = host.Services.GetRequiredService<IBotLifetime>();

            await host.RunAsync();
        } while (lifetime.IsRestarting);

        await Log.CloseAndFlushAsync();
    }

    /// <summary>
    /// Creates the host that runs the bot.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The application host.</returns>
    private static IHost CreateHost(string[] args)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new() { Args = args });
        builder.Services
            .AddHostedService<Bot>()
            .RegisterServices(typeof(Bot).Assembly)
            .AddDiscordBot()
            .AddSingleton(x => x.GetRequiredService<IConfigLoader>().LoadCredentials(AkkoEnvironment.CredsPath))
            .AddSingleton(x => x.GetRequiredService<IConfigLoader>().LoadConfig<BotConfig>(AkkoEnvironment.BotConfigPath))
            .AddSingleton(x => x.GetRequiredService<IConfigLoader>().LoadConfig<LogConfig>(AkkoEnvironment.LogConfigPath))
            .AddSerilog((ioc, logBuilder) => ioc.GetRequiredService<ILoggerLoader>().ConfigureLogger(logBuilder));

        return builder.Build();
    }
}
