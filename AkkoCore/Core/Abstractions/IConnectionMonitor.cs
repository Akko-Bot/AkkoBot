using AkkoCore.Core.Common;
using System;
using System.Threading.Tasks;

namespace AkkoCore.Core.Abstractions;

/// <summary>
/// Represents an object that tracks the connection of each shard to Discord.
/// </summary>
public interface IConnectionMonitor : IDisposable
{
    /// <summary>
    /// Completes when a shard is considered to be permanently offline.
    /// </summary>
    /// <remarks>Only the first failure is reported.</remarks>
    Task<ConnectionFailure> Failure { get; }

    /// <summary>
    /// Signals that the shard has an active session.
    /// </summary>
    /// <param name="shardId">The ID of the shard.</param>
    void SetOnline(int shardId);

    /// <summary>
    /// Signals that the shard does not have an active session.
    /// </summary>
    /// <param name="shardId">The ID of the shard.</param>
    /// <remarks>Calling this multiple times does not extend the time the shard has to recover.</remarks>
    void SetOffline(int shardId);

    /// <summary>
    /// Signals that the connection of the shard is not responding.
    /// </summary>
    /// <param name="shardId">The ID of the shard.</param>
    void SetZombied(int shardId);
}
