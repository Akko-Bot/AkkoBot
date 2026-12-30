using Microsoft.Extensions.Http.Logging;
using Microsoft.Extensions.Logging;

namespace AkkoBot.Core.Logging;

/// <summary>
/// Logs the requests to Discord that failed to get a response.
/// </summary>
/// <remarks>DSharpPlus retries these requests without logging them.</remarks>
[Service<FailedRequestLogger>(ServiceLifetime.Singleton)]
internal sealed class FailedRequestLogger : IHttpClientLogger
{
    private readonly ILogger<FailedRequestLogger> _logger;

    /// <summary>
    /// Logs the requests to Discord that failed to get a response.
    /// </summary>
    /// <param name="logger">The logger to use.</param>
    public FailedRequestLogger(ILogger<FailedRequestLogger> logger)
        => _logger = logger;

    /// <inheritdoc />
    public object? LogRequestStart(HttpRequestMessage request)
        => null;

    /// <inheritdoc />
    public void LogRequestStop(object? context, HttpRequestMessage request, HttpResponseMessage response, TimeSpan elapsed)
    {
    }

    /// <inheritdoc />
    public void LogRequestFailed(object? context, HttpRequestMessage request, HttpResponseMessage? response, Exception exception, TimeSpan elapsed)
    {
        // DSharpPlus cancels a request when it gives up on it, and then throws to the caller.
        if (exception is OperationCanceledException)
            return;

        _logger.LogWarning("Request to Discord failed: {Method} {Url} - {Reason}", request.Method, request.RequestUri, exception.Message);
    }
}
