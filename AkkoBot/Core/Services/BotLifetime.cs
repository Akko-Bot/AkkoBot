using AkkoBot.Core.Services.Abstractions;
using Microsoft.Extensions.Hosting;

namespace AkkoBot.Core.Services;

/// <summary>
/// Manages the shutdown of a <see cref="Bot"/>.
/// </summary>
[Service<IBotLifetime>(ServiceLifetime.Singleton)]
internal sealed class BotLifetime : IBotLifetime
{
    private readonly IHostApplicationLifetime _lifetime;

    /// <inheritdoc />
    public bool IsRestarting { get; private set; }

    /// <summary>
    /// Manages the shutdown of a <see cref="Bot"/>.
    /// </summary>
    /// <param name="lifetime">The host app lifetime.</param>
    public BotLifetime(IHostApplicationLifetime lifetime)
        => _lifetime = lifetime;

    /// <inheritdoc />
    public void StopApplication()
    {
        IsRestarting = false;
        _lifetime.StopApplication();
    }

    /// <inheritdoc />
    public void RestartApplication()
    {
        IsRestarting = true;
        _lifetime.StopApplication();
    }
}
