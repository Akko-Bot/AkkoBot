using AkkoCore.Common;
using AkkoCore.Config;
using AkkoCore.Config.Abstractions;
using AkkoCore.Config.Models;
using AkkoCore.Core.Abstractions;
using AkkoCore.Core.Common;
using AkkoCore.Services.Database;
using DSharpPlus;
using Microsoft.Extensions.Logging;
using Npgsql;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace AkkoCore.Core;

/// <summary>
/// Represents a bot that connects to Discord.
/// </summary>
public sealed class Bot : IDisposable
{
    private BotCore? _botCore;
    private BotExitReason _exitReason;

    private readonly CancellationTokenSource _cTokenSource;
    private readonly IBotLifetime _lifetime;
    private readonly IConnectionMonitor _connectionMonitor = new ConnectionMonitor();

    /// <summary>
    /// Initializes a Discord bot.
    /// </summary>
    /// <param name="cTokenSource">Cancellation token to signal the bot to stop running.</param>
    public Bot(CancellationTokenSource cTokenSource)
    {
        _cTokenSource = cTokenSource;
        _lifetime = new BotLifetime(cTokenSource);
    }

    /// <summary>
    /// Initializes the bot and connects it to Discord.
    /// </summary>
    /// <returns>The reason why the bot stopped running.</returns>
    public async Task<BotExitReason> RunAsync()
    {
        try
        {
            // Load up credentials
            var configLoader = new ConfigLoader();
            var creds = configLoader.LoadCredentials(AkkoEnvironment.CredsPath);
            var botConfig = configLoader.LoadConfig<BotConfig>(AkkoEnvironment.BotConfigPath);
            var logConfig = configLoader.LoadConfig<LogConfig>(AkkoEnvironment.LogConfigPath);

            // Initialize bot configuration
            _botCore = await new BotCoreBuilder(creds, botConfig, logConfig)
                .WithSingletonService<IConfigLoader>(configLoader)
                .WithSingletonService(_lifetime)
                .WithSingletonService(_connectionMonitor)
                .WithDefaultLogging()
                .WithDefaultServices()
                .WithDefaultDbContext()
                .BuildDefaultAsync();

            // Block the program until it is closed or permanently disconnected.
            var connection = ConnectAsync(_botCore);
            await Task.WhenAny(connection, _connectionMonitor.Failure);

            if (!_connectionMonitor.Failure.IsCompleted || _cTokenSource.IsCancellationRequested)
                await connection;

            LogConnectionFailure(_botCore, await _connectionMonitor.Failure);
        }
        catch (OperationCanceledException) when (_cTokenSource.IsCancellationRequested)
        {
            Console.WriteLine();

            if (!_lifetime.RestartBot)
                return _exitReason = BotExitReason.Shutdown;

            _botCore?.BotShardedClient.Logger.LogWarning(
                new EventId(LoggerEvents.ConnectionClose.Id, "Restart"),
                @"A restart has been requested."
            );

            return _exitReason = BotExitReason.Restart;
        }
        catch (InvalidCredentialsException ex)
        {
            // The user has already been asked to correct the credentials
            PrintError(ex.Message + Environment.NewLine);
        }
        catch (InvalidConnectionStringException ex)
        {
            PrintFatalError(ex.Message + Environment.NewLine);
        }
        catch (Exception ex) when ((ex as NpgsqlException ?? ex.InnerException) is NpgsqlException dbException)
        {
            PrintFatalError(
                "An error has occurred while attempting to establish a connection with the database. " +
                "Make sure your credentials are correct and that you don't have " +
                "a firewall or any external software blocking the connection." + Environment.NewLine +
                dbException.Message + Environment.NewLine
            );
        }
        catch (Exception ex)
        {
            PrintFatalError(
                @"An error has occurred while attempting to connect to Discord. " +
                @"Make sure your credentials are correct and that you don't have " +
                $"a firewall or any external software blocking the connection. Error message:" + Environment.NewLine +
                Environment.NewLine + ex.Message + Environment.NewLine
            );
        }

        return _exitReason = BotExitReason.Failure;
    }

    public void Dispose()
    {
        _connectionMonitor.Dispose();
        _cTokenSource?.Dispose();
        _lifetime?.Dispose();

        // Closing the connection to Discord can hang if the bot is offline
        _botCore?.Dispose(_exitReason is not BotExitReason.Failure);
        _botCore = null;

        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Connects the bot to Discord and waits until it is asked to stop.
    /// </summary>
    /// <param name="botCore">The bot to be connected.</param>
    /// <exception cref="OperationCanceledException">Occurs when the bot is asked to stop.</exception>
    private async Task ConnectAsync(BotCore botCore)
    {
        await botCore.BotShardedClient.StartAsync();
        await Task.Delay(Timeout.Infinite, _cTokenSource.Token);
    }

    /// <summary>
    /// Logs the reason why the bot is permanently disconnected.
    /// </summary>
    /// <param name="botCore">The bot that got disconnected.</param>
    /// <param name="failure">The connection failure.</param>
    private void LogConnectionFailure(BotCore botCore, ConnectionFailure failure)
    {
        botCore.BotShardedClient.Logger.LogCritical(
            new EventId(LoggerEvents.ConnectionFailure.Id, "Offline"),
            "{Message}",
            (failure.IsZombied)
                ? $"The connection of shard {failure.ShardId} stopped responding. The program will be closed."
                : $"Shard {failure.ShardId} could not reconnect to Discord in time. The program will be closed."
        );
    }

    /// <summary>
    /// Prints an error and lets the user read it before the program closes.
    /// </summary>
    /// <param name="text">The text to be printed.</param>
    private void PrintFatalError(string text)
    {
        PrintError(text);

        // Don't wait for input if there is no terminal attached
        if (Console.IsInputRedirected)
            return;

        Console.WriteLine("Press Enter to exit.");
        Console.ReadLine();
    }

    /// <summary>
    /// Prints the specified text to the console in red.
    /// </summary>
    /// <param name="text">The text to be printed.</param>
    private void PrintError(string text)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(text);
        Console.ResetColor();
    }
}