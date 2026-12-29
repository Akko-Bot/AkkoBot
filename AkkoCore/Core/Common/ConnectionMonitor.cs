using AkkoCore.Core.Abstractions;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AkkoCore.Core.Common;

/// <summary>
/// Tracks the connection of each shard and reports when one of them is permanently offline.
/// </summary>
public sealed class ConnectionMonitor : IConnectionMonitor
{
    private readonly object _lock = new();
    private readonly Dictionary<int, ITimer> _offlineShards = new();
    private readonly TaskCompletionSource<ConnectionFailure> _failure = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TimeSpan _timeLimit;
    private readonly TimeProvider _timeProvider;
    private bool _isDisposed;

    /// <summary>
    /// The default time a shard has to recover its connection.
    /// </summary>
    public static TimeSpan DefaultTimeLimit { get; } = TimeSpan.FromMinutes(5);

    public Task<ConnectionFailure> Failure
        => _failure.Task;

    /// <summary>
    /// Initializes a connection monitor.
    /// </summary>
    /// <param name="timeLimit">How long a shard can stay offline. Defaults to <see cref="DefaultTimeLimit"/>.</param>
    /// <param name="timeProvider">The provider of timers. Defaults to the system's.</param>
    public ConnectionMonitor(TimeSpan? timeLimit = default, TimeProvider? timeProvider = default)
    {
        _timeLimit = timeLimit ?? DefaultTimeLimit;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public void SetOnline(int shardId)
    {
        lock (_lock)
        {
            if (_offlineShards.Remove(shardId, out var timer))
                timer.Dispose();
        }
    }

    public void SetOffline(int shardId)
    {
        lock (_lock)
        {
            // The time limit counts from the first disconnection, so don't replace existing timers
            if (_isDisposed || _offlineShards.ContainsKey(shardId))
                return;

            // The timer is started after it's stored, so its callback can always find it
            var timer = _timeProvider.CreateTimer(OnTimeLimit, shardId, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            _offlineShards.Add(shardId, timer);
            timer.Change(_timeLimit, Timeout.InfiniteTimeSpan);
        }
    }

    public void SetZombied(int shardId)
        => Fail(new(shardId, true));

    public void Dispose()
    {
        lock (_lock)
        {
            _isDisposed = true;

            foreach (var timer in _offlineShards.Values)
                timer.Dispose();

            _offlineShards.Clear();
        }

        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Reports the shard as offline if it hasn't recovered in the meantime.
    /// </summary>
    /// <param name="state">The ID of the shard.</param>
    private void OnTimeLimit(object? state)
    {
        var shardId = (int)state!;

        lock (_lock)
        {
            if (_offlineShards.ContainsKey(shardId))
                Fail(new(shardId, false));
        }
    }

    /// <summary>
    /// Reports the first failure and ignores the subsequent ones.
    /// </summary>
    /// <param name="failure">The failure to be reported.</param>
    private void Fail(ConnectionFailure failure)
    {
        lock (_lock)
        {
            if (!_isDisposed)
                _failure.TrySetResult(failure);
        }
    }
}
