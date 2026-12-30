using AkkoBot.Common;
using AkkoBot.Core;
using AkkoBot.Core.Config.Models;
using AkkoBot.Extensions;
using AkkoTests.Models;
using DSharpPlus;
using DSharpPlus.Clients;
using DSharpPlus.Extensions;
using DSharpPlus.Net.Abstractions;
using Kotz.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Newtonsoft.Json.Linq;
using Serilog;
using Serilog.Events;
using System.Globalization;
using System.Threading.Channels;
using Xunit;

namespace AkkoTests.Discord;

/// <summary>
/// Tests the logs of commands that are sent by a fake version of Discord.
/// </summary>
public sealed class CommandLoggerTests
{
    private const string _guildEvent =
        """
        {
            "id": "10", "name": "Gensokyo", "owner_id": "2", "member_count": 1, "roles": [{ "id": "10", "name": "everyone", "permissions": "8" }], "emojis": [],
            "features": [], "voice_states": [], "presences": [], "threads": [], "stage_instances": [], "stickers": [], "guild_scheduled_events": [],
            "channels": [{ "id": "20", "type": 0, "name": "shrine", "position": 0, "permission_overwrites": [] }],
            "members": [{ "user": { "id": "1", "username": "Akko", "discriminator": "0", "bot": true }, "roles": [], "joined_at": "2024-01-01T00:00:00Z" }]
        }
        """;

    private const string _messageEvent =
        """
        {
            "id": "30", "channel_id": "20", "guild_id": "10", "type": 0, "timestamp": "2024-01-01T00:00:00Z", "tts": false, "mention_everyone": false,
            "author": { "id": "2", "username": "Kotz", "discriminator": "0" }, "member": { "roles": [], "joined_at": "2024-01-01T00:00:00Z" },
            "mentions": [], "mention_roles": [], "attachments": [], "embeds": []
        }
        """;

    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [Theory]
    [InlineData("Default", AkkoLogging.DefaultLogMessageTemplate, "[Shard 0]\n      User: Kotz [2]\n      Server: Gensokyo [10]\n      Channel: #shrine [20]\n      Command: say hello")]
    [InlineData("Simple", AkkoLogging.SimpleLogMessageTemplate, "[0] | g: 10 | c: 20 | u: 2 | msg: say hello")]
    [InlineData("Minimalist", AkkoLogging.MinimalistLogMessageTemplate, "[0] | Gensokyo | #shrine | Kotz: say hello")]
    [InlineData("{Command} by {Username}", "{Command} by {Username}", "say hello by Kotz")]
    [InlineData("A command was used", "A command was used", "A command was used")]
    internal async Task SuccessfulCommandIsLoggedAsync(string setting, string expectedTemplate, string expectedMessage)
    {
        var log = await RunCommandAsync(setting, "say hello");

        Assert.Equal(LogEventLevel.Information, log.Level);
        Assert.Equal(expectedTemplate, log.MessageTemplate.Text);
        Assert.Equal(expectedMessage, Render(log));

        // The properties of a log are the ones in its template and the ones Serilog adds to all logs.
        Assert.Equal(
            log.MessageTemplate.Tokens.OfType<Serilog.Parsing.PropertyToken>().Select(x => x.PropertyName).Append("SourceContext").Order(),
            log.Properties.Keys.Order()
        );
    }

    [Fact]
    internal async Task UnknownPlaceholderIsLoggedAsTextAsync()
    {
        var log = await RunCommandAsync("{Command} {Typo}", "say hello");

        Assert.Equal("say hello {Typo}", Render(log));
    }

    [Fact]
    internal async Task FailedCommandIsLoggedAsync()
    {
        var log = await RunCommandAsync("Simple", "error");

        Assert.Equal(LogEventLevel.Error, log.Level);
        Assert.Equal(AkkoLogging.SimpleLogMessageTemplate, log.MessageTemplate.Text);
        Assert.StartsWith(
            $"[0] | g: 10 | c: 20 | u: 2 | msg: error {Environment.NewLine}{AkkoBot.Common.AnsiColor.Red}System.InvalidOperationException: This is a command that failed.",
            Render(log),
            StringComparison.Ordinal
        );
    }

    /// <summary>
    /// Sends a command to the bot.
    /// </summary>
    /// <param name="messageTemplate">The template setting for command logs.</param>
    /// <param name="command">The command, without a prefix.</param>
    /// <returns>The log of the command.</returns>
    private static async Task<LogEvent> RunCommandAsync(string messageTemplate, string command)
    {
        var collector = new LogCollector();
        using var host = CreateHost(collector, new LogConfig() { LogMessageTemplate = messageTemplate });
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(_timeout);

        await host.StartAsync(timeout.Token);

        var client = host.Services.GetRequiredService<DiscordClient>();
        var gateway = host.Services.GetRequiredKeyedService<Channel<GatewayPayload>>("DSharpPlus.Gateway.EventChannel");
        var message = JObject.Parse(_messageEvent);
        message["content"] = "<@1> " + command;

        while (!client.AllShardsConnected)
            await Task.Delay(10, timeout.Token);

        await gateway.Writer.WriteAsync(CreateEvent("GUILD_CREATE", JObject.Parse(_guildEvent)), timeout.Token);

        while (!client.Guilds.ContainsKey(10))
            await Task.Delay(10, timeout.Token);

        await gateway.Writer.WriteAsync(CreateEvent("MESSAGE_CREATE", message), timeout.Token);

        LogEvent? log;

        while ((log = collector.Logs.FirstOrDefault(IsCommandLog)) is null)
            await Task.Delay(10, timeout.Token);

        await host.StopAsync(timeout.Token);

        return log;
    }

    /// <summary>
    /// Checks if a log was written by the command logger.
    /// </summary>
    /// <param name="log">The log.</param>
    /// <returns><see langword="true"/> if it was, <see langword="false"/> otherwise.</returns>
    private static bool IsCommandLog(LogEvent log)
        => log.Properties["SourceContext"] is ScalarValue { Value: "AkkoBot.Discord.Events.Logging.CommandLogger" };

    /// <summary>
    /// Renders the message of a log like the log templates do, without quotes around text.
    /// </summary>
    /// <param name="log">The log.</param>
    /// <returns>The message.</returns>
    private static string Render(LogEvent log)
    {
        using var writer = new StringWriter(CultureInfo.InvariantCulture);
        new Serilog.Formatting.Display.MessageTemplateTextFormatter("{Message:l}", CultureInfo.InvariantCulture).Format(log, writer);

        return writer.ToString();
    }

    /// <summary>
    /// Creates a gateway event.
    /// </summary>
    /// <param name="name">The name of the event.</param>
    /// <param name="data">The data of the event.</param>
    /// <returns>The event.</returns>
    private static GatewayPayload CreateEvent(string name, JObject data)
        => new() { OpCode = GatewayOpCode.Dispatch, EventName = name, Data = data };

    /// <summary>
    /// Creates a host that runs the bot without accessing the network.
    /// </summary>
    /// <param name="collector">The object that stores the logs.</param>
    /// <param name="logConfig">The log settings.</param>
    /// <returns>The host.</returns>
    private static IHost CreateHost(LogCollector collector, LogConfig logConfig)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Services
            .AddHostedService<Bot>()
            .RegisterServices(typeof(Bot).Assembly)
            .AddSingleton(new Credentials())
            .AddSingleton(new BotConfig())
            .AddSingleton(logConfig)
            .AddSerilog((_, logBuilder) => logBuilder.WriteTo.Sink(collector))
            .AddDiscordBot()
            .DisableGateway()
            .AddSingleton<IShardOrchestrator, FakeShardOrchestrator>()
            .AddHttpClient("DSharpPlus.Rest.HttpClient")
            .ConfigurePrimaryHttpMessageHandler(() => new FakeDiscordApi());

        return builder.Build();
    }
}