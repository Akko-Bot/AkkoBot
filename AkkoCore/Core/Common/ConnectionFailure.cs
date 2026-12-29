namespace AkkoCore.Core.Common;

/// <summary>
/// Represents a shard that is permanently offline.
/// </summary>
/// <param name="ShardId">The ID of the shard.</param>
/// <param name="IsZombied">Defines whether the connection stopped responding, as opposed to not being reestablished in time.</param>
public sealed record ConnectionFailure(int ShardId, bool IsZombied);
