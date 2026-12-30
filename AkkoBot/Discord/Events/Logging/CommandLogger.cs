using AkkoBot.Core.Config.Abstractions;
using AkkoBot.Core.Logging.Models;
using AkkoBot.Discord.Events.Logging.Abstractions;
using DSharpPlus.Commands;
using DSharpPlus.Commands.EventArgs;
using Microsoft.Extensions.Logging;

namespace AkkoBot.Discord.Events.Logging;

/// <summary>
/// Logs bot commands.
/// </summary>
[Service<ICommandLogger>(ServiceLifetime.Singleton)]
internal sealed class CommandLogger : ICommandLogger
{
    private readonly ILoggerLoader _loggerLoader;
    private readonly ILogger<CommandLogger> _logger;

    /// <summary>
    /// Logs bot commands.
    /// </summary>
    /// <param name="loggerLoader">The log loader.</param>
    /// <param name="logger">The logger to use.</param>
    public CommandLogger(ILoggerLoader loggerLoader, ILogger<CommandLogger> logger)
    {
        _loggerLoader = loggerLoader;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task LogSuccessAsync(CommandsExtension cmdsExt, CommandExecutedEventArgs eventArgs)
    {
        LogCommand(LogLevel.Information, new CommandLogArguments(eventArgs.Context));
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task LogErrorAsync(CommandsExtension cmdsExt, CommandErroredEventArgs eventArgs)
    {
        LogCommand(LogLevel.Error, new CommandLogArguments(eventArgs.Context, eventArgs.Exception));
        return Task.CompletedTask;
    }

    /// <summary>
    /// Logs a command with the message template chosen by the user.
    /// </summary>
    /// <param name="logLevel">The severity of the log.</param>
    /// <param name="logArguments">The arguments of the log.</param>
    private void LogCommand(LogLevel logLevel, CommandLogArguments logArguments)
    {
        if (!_logger.IsEnabled(logLevel))
            return;

        // The template comes from the log settings, so it may have placeholders that don't exist.
        // LogInformation and LogError match arguments by position, and the log is lost when one is missing.
        var template = _loggerLoader.LogMessageTemplate;
        _logger.Log(logLevel, default, logArguments.GetLogState(template), null, (_, _) => logArguments.Format(template));
    }
}