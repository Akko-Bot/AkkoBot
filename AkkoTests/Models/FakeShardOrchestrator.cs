using DSharpPlus.Clients;
using DSharpPlus.Entities;

namespace AkkoTests.Models;

/// <summary>
/// Replaces Discord's gateway with a single shard that never sends anything.
/// </summary>
/// <remarks>The one from <c>DisableGateway()</c> has no shards, so it can't be used with guilds.</remarks>
internal sealed class FakeShardOrchestrator : IShardOrchestrator
{
    /// <inheritdoc />
    public bool AllShardsConnected { get; private set; }

    /// <inheritdoc />
    public int TotalShardCount { get; } = 1;

    /// <inheritdoc />
    public int ConnectedShardCount { get; } = 1;

    /// <inheritdoc />
    public ValueTask StartAsync(DiscordActivity? activity, DiscordUserStatus? status, DateTimeOffset? idleSince)
        => SetConnection(true);

    /// <inheritdoc />
    public ValueTask StopAsync()
        => SetConnection(false);

    /// <inheritdoc />
    public ValueTask ReconnectAsync()
        => SetConnection(true);

    /// <inheritdoc />
    public ValueTask SendOutboundEventAsync(byte[] payload, ulong guildId)
        => ValueTask.CompletedTask;

    /// <inheritdoc />
    public ValueTask BroadcastOutboundEventAsync(byte[] payload)
        => ValueTask.CompletedTask;

    /// <inheritdoc />
    public bool IsConnected(ulong guildId)
        => AllShardsConnected;

    /// <inheritdoc />
    public bool IsConnected(int shardId)
        => AllShardsConnected;

    /// <inheritdoc />
    public TimeSpan GetConnectionLatency(ulong guildId)
        => TimeSpan.Zero;

    /// <inheritdoc />
    public TimeSpan GetConnectionLatency(int shardId)
        => TimeSpan.Zero;

    /// <inheritdoc />
    public IEnumerable<int> GetShardIds()
        => [0];

    /// <summary>
    /// Sets whether the shard is connected.
    /// </summary>
    /// <param name="isConnected">Whether the shard is connected.</param>
    private ValueTask SetConnection(bool isConnected)
    {
        AllShardsConnected = isConnected;
        return ValueTask.CompletedTask;
    }
}