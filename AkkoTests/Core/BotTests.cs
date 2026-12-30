using AkkoBot.Core;
using AkkoBot.Core.Config.Models;
using AkkoBot.Core.Services.Abstractions;
using AkkoBot.Extensions;
using AkkoTests.Models;
using DSharpPlus;
using DSharpPlus.Commands;
using DSharpPlus.Extensions;
using DSharpPlus.Net;
using Kotz.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Net;
using Xunit;

namespace AkkoTests.Core;

/// <summary>
/// Tests the lifetime of the bot against a fake version of Discord.
/// </summary>
public sealed class BotTests : IDisposable
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(20);

    /// <inheritdoc />
    public void Dispose()
        => Environment.ExitCode = 0;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    internal async Task BotStopsWhenRequestedAsync(bool isRestarting)
    {
        using var host = CreateHost(new FakeDiscordApi(), TimeProvider.System);
        var lifetime = host.Services.GetRequiredService<IBotLifetime>();
        var client = host.Services.GetRequiredService<DiscordClient>();

        await host.StartAsync(TestContext.Current.CancellationToken);
        await WaitForConnectionAsync(client);

        Assert.Superset(
            new HashSet<string>() { "ping", "say", "error", "die", "restart" },
            host.Services.GetRequiredService<CommandsExtension>().Commands.Keys.ToHashSet()
        );

        if (isRestarting)
            lifetime.RestartApplication();
        else
            lifetime.StopApplication();

        await host.WaitForShutdownAsync(TestContext.Current.CancellationToken).WaitAsync(_timeout, TestContext.Current.CancellationToken);

        Assert.Equal(isRestarting, lifetime.IsRestarting);
        Assert.False(client.AllShardsConnected);
        Assert.Equal(0, Environment.ExitCode);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.InternalServerError)]
    internal async Task BotExitsWhenLoginFailsAsync(HttpStatusCode statusCode)
    {
        using var host = CreateHost(new FakeDiscordApi(statusCode), TimeProvider.System);

        await host.RunAsync(TestContext.Current.CancellationToken).WaitAsync(_timeout, TestContext.Current.CancellationToken);

        Assert.Equal(1, Environment.ExitCode);
    }

    [Fact]
    internal async Task BotExitsWhenDiscordIsUnreachableAsync()
    {
        using var host = CreateHost(new UnreachableDiscordApi(), TimeProvider.System, TimeSpan.FromSeconds(1));

        await host.RunAsync(TestContext.Current.CancellationToken).WaitAsync(_timeout, TestContext.Current.CancellationToken);

        Assert.Equal(1, Environment.ExitCode);
    }

    [Fact]
    internal async Task BotStopsPromptlyDuringLoginAsync()
    {
        var api = new UnreachableDiscordApi();
        using var host = CreateHost(api, TimeProvider.System);

        await host.StartAsync(TestContext.Current.CancellationToken);
        await api.FirstRequest.WaitAsync(_timeout, TestContext.Current.CancellationToken);
        await host.StopAsync(TestContext.Current.CancellationToken).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.Equal(0, Environment.ExitCode);
    }

    [Fact]
    internal async Task BotExitsWhenItStaysOfflineAsync()
    {
        using var host = CreateHost(new FakeDiscordApi(), new FastTimeProvider());
        var client = host.Services.GetRequiredService<DiscordClient>();

        await host.StartAsync(TestContext.Current.CancellationToken);
        await WaitForConnectionAsync(client);
        await client.DisconnectAsync();
        await host.WaitForShutdownAsync(TestContext.Current.CancellationToken).WaitAsync(_timeout, TestContext.Current.CancellationToken);

        Assert.Equal(1, Environment.ExitCode);
    }

    /// <summary>
    /// Waits until the client is connected.
    /// </summary>
    /// <param name="client">The Discord client.</param>
    private static async Task WaitForConnectionAsync(DiscordClient client)
    {
        using var timeout = new CancellationTokenSource(_timeout);

        while (!client.AllShardsConnected)
            await Task.Delay(10, timeout.Token);
    }

    /// <summary>
    /// Creates a host that runs the bot without accessing the network.
    /// </summary>
    /// <param name="api">The fake REST API.</param>
    /// <param name="timeProvider">The clock used by the bot.</param>
    /// <param name="requestTimeout">For how long DSharpPlus retries a request or <see langword="null"/> to use its default.</param>
    /// <returns>The host.</returns>
    private static IHost CreateHost(HttpMessageHandler api, TimeProvider timeProvider, TimeSpan? requestTimeout = null)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Services
            .AddLogging()
            .AddHostedService<Bot>()
            .RegisterServices(typeof(Bot).Assembly)
            .AddSingleton(new Credentials())
            .AddSingleton(new BotConfig())
            .AddSingleton(new LogConfig())
            .AddSingleton(timeProvider)
            .AddDiscordBot()
            .DisableGateway()
            .AddHttpClient("DSharpPlus.Rest.HttpClient")
            .ConfigurePrimaryHttpMessageHandler(() => api);

        if (requestTimeout is not null)
            builder.Services.Configure<RestClientOptions>(x => x.Timeout = requestTimeout.Value);

        return builder.Build();
    }
}
