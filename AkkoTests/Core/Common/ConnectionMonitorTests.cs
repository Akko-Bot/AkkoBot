using AkkoCore.Core.Common;
using Microsoft.Extensions.Time.Testing;
using System;
using System.Threading.Tasks;
using Xunit;

namespace AkkoTests.Core.Common;

public sealed class ConnectionMonitorTests : IDisposable
{
    private readonly FakeTimeProvider _time = new();
    private readonly ConnectionMonitor _monitor;

    public ConnectionMonitorTests()
        => _monitor = new(TimeSpan.FromMinutes(5), _time);

    public void Dispose()
        => _monitor.Dispose();

    [Fact]
    internal async Task OfflineShardFailsAfterTimeLimitTest()
    {
        _monitor.SetOffline(3);
        _time.Advance(TimeSpan.FromSeconds(299));
        Assert.False(_monitor.Failure.IsCompleted);

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(new ConnectionFailure(3, false), await _monitor.Failure);
    }

    [Fact]
    internal void RecoveredShardDoesNotFailTest()
    {
        _monitor.SetOffline(0);
        _time.Advance(TimeSpan.FromMinutes(4));
        _monitor.SetOnline(0);
        _time.Advance(TimeSpan.FromMinutes(10));

        Assert.False(_monitor.Failure.IsCompleted);
    }

    [Fact]
    internal void RecoveryRestartsTimeLimitTest()
    {
        _monitor.SetOffline(0);
        _time.Advance(TimeSpan.FromMinutes(4));
        _monitor.SetOnline(0);
        _monitor.SetOffline(0);
        _time.Advance(TimeSpan.FromMinutes(4));
        Assert.False(_monitor.Failure.IsCompleted);

        _time.Advance(TimeSpan.FromMinutes(1));
        Assert.True(_monitor.Failure.IsCompleted);
    }

    [Fact]
    internal void RepeatedDisconnectionsDoNotExtendTimeLimitTest()
    {
        for (var minute = 0; minute < 5; minute++)
        {
            Assert.False(_monitor.Failure.IsCompleted);
            _monitor.SetOffline(0);
            _time.Advance(TimeSpan.FromMinutes(1));
        }

        Assert.True(_monitor.Failure.IsCompleted);
    }

    [Fact]
    internal async Task HealthyShardDoesNotHideOfflineShardTest()
    {
        _monitor.SetOffline(0);
        _monitor.SetOffline(1);
        _monitor.SetOnline(0);
        _time.Advance(TimeSpan.FromMinutes(5));

        Assert.Equal(new ConnectionFailure(1, false), await _monitor.Failure);
    }

    [Fact]
    internal async Task ZombiedShardFailsImmediatelyTest()
    {
        _monitor.SetZombied(2);
        _monitor.SetZombied(1);

        Assert.True(_monitor.Failure.IsCompleted);
        Assert.Equal(new ConnectionFailure(2, true), await _monitor.Failure);
    }

    [Fact]
    internal void DisposedMonitorDoesNotFailTest()
    {
        _monitor.SetOffline(0);
        _monitor.Dispose();
        _monitor.SetOffline(1);
        _monitor.SetZombied(1);
        _time.Advance(TimeSpan.FromMinutes(10));

        Assert.False(_monitor.Failure.IsCompleted);
    }
}
