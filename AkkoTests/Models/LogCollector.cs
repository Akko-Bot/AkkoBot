using Serilog.Core;
using Serilog.Events;
using System.Collections.Concurrent;

namespace AkkoTests.Models;

/// <summary>
/// Stores the logs written by Serilog.
/// </summary>
internal sealed class LogCollector : ILogEventSink
{
    /// <summary>
    /// The logs that have been written.
    /// </summary>
    public ConcurrentQueue<LogEvent> Logs { get; } = new();

    /// <inheritdoc />
    public void Emit(LogEvent logEvent)
        => Logs.Enqueue(logEvent);
}