namespace AkkoBot.Core.Services.Abstractions;

/// <summary>
/// Manages the shutdown of a <see cref="Bot"/>.
/// </summary>
public interface IBotLifetime
{
    /// <summary>
    /// Determines whether the bot should be started again after it stops.
    /// </summary>
    bool IsRestarting { get; }

    /// <summary>
    /// Terminates the bot.
    /// </summary>
    void StopApplication();

    /// <summary>
    /// Restarts the bot.
    /// </summary>
    void RestartApplication();
}
