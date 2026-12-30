using AkkoBot.Core.Services.Abstractions;
using DSharpPlus;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AkkoBot.Core;

/// <summary>
/// Represents a bot that connects to Discord.
/// </summary>
public sealed class Bot : BackgroundService
{
    private static readonly TimeSpan _connectionCheckInterval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan _maxOfflineTime = TimeSpan.FromMinutes(5);
    private readonly DiscordClient _client;
    private readonly IBotLifetime _lifetime;
    private readonly ILogger<Bot> _logger;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Represents a bot that connects to Discord.
    /// </summary>
    /// <param name="client">The Discord client.</param>
    /// <param name="lifetime">The bot lifetime.</param>
    /// <param name="logger">The host logger.</param>
    /// <param name="timeProvider">The time provider.</param>
    public Bot(DiscordClient client, IBotLifetime lifetime, ILogger<Bot> logger, TimeProvider timeProvider)
    {
        _client = client;
        _lifetime = lifetime;
        _logger = logger;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Starting AkkoBot v{Version}", AkkoConstants.BotVersion);

        try
        {
            await _client.ConnectAsync().WaitAsync(stoppingToken);
            await WaitUntilOfflineAsync(stoppingToken);

            _logger.LogCritical("The bot has been offline for {Time}. Shutting down.", _maxOfflineTime);
            StopWithError();
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            if (_lifetime.IsRestarting)
                _logger.LogInformation("Application is restarting...");
        }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, "The bot could not connect to Discord. Shutting down.");
            StopWithError();
        }
        finally
        {
            DisposeClient();
        }
    }

    /// <summary>
    /// Stops the application and reports to the operating system that it failed.
    /// </summary>
    private void StopWithError()
    {
        Environment.ExitCode = 1;
        _lifetime.StopApplication();
    }

    /// <summary>
    /// Waits until the bot has been disconnected from Discord for longer than it is allowed to.
    /// </summary>
    /// <param name="cToken">The cancellation token.</param>
    /// <remarks>
    /// DSharpPlus reconnects by itself, but it silently gives up when Discord rejects the connection
    /// (due to disallowed intents, for example). This prevents the bot from running while offline.
    /// </remarks>
    /// <exception cref="OperationCanceledException">Occurs when <paramref name="cToken"/> is cancelled.</exception>
    private async Task WaitUntilOfflineAsync(CancellationToken cToken)
    {
        using var timer = new PeriodicTimer(_connectionCheckInterval, _timeProvider);
        var lastOnline = _timeProvider.GetTimestamp();

        while (_timeProvider.GetElapsedTime(lastOnline) < _maxOfflineTime)
        {
            await timer.WaitForNextTickAsync(cToken);

            if (_client.AllShardsConnected)
                lastOnline = _timeProvider.GetTimestamp();
        }
    }

    /// <summary>
    /// Disconnects and disposes the Discord client.
    /// </summary>
    private void DisposeClient()
    {
        // The client throws if it's disposed while offline. The host would dispose it anyway,
        // but then the exception would prevent the application from exiting or restarting.
        try
        {
            _client.Dispose();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "The Discord client was not connected when it was disposed.");
        }
    }
}
