namespace AkkoCore.Core.Common;

/// <summary>
/// Defines why a <see cref="Bot"/> stopped running.
/// </summary>
public enum BotExitReason
{
    /// <summary>
    /// The bot was asked to shut down.
    /// </summary>
    Shutdown,

    /// <summary>
    /// The bot was asked to restart.
    /// </summary>
    Restart,

    /// <summary>
    /// The bot failed to start or to stay connected.
    /// </summary>
    Failure
}
