using AkkoBot.Core.Services.Abstractions;
using DSharpPlus.Commands;

namespace AkkoBot.Discord.Commands.Modules.Basic;

/// <summary>
/// Demo commands.
/// </summary>
internal sealed class BasicCommands
{
    private readonly IBotLifetime _restartState;

    /// <summary>
    /// Demo commands
    /// </summary>
    /// <param name="restartState">The bot lifetime.</param>
    public BasicCommands(IBotLifetime restartState)
        => _restartState = restartState;

    [Command("ping")]
    public static async Task PingAsync(CommandContext context)
        => await context.RespondAsync($"{context.Client.GetConnectionLatency(context.Guild?.Id ?? 0).TotalMilliseconds:0} ms");

    [Command("say")]
    public static async Task SayAsync(CommandContext context, string message)
        => await context.RespondAsync(message);

    [Command("error")]
    public static Task SayAsync(CommandContext context)
        => throw new InvalidOperationException("This is a command that failed.");

    [Command("die")]
    public Task DieAsync(CommandContext _)
    {
        _restartState.StopApplication();
        return Task.CompletedTask;
    }

    [Command("restart")]
    public Task RestartAsync(CommandContext _)
    {
        _restartState.RestartApplication();
        return Task.CompletedTask;
    }
}