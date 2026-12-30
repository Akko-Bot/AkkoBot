namespace AkkoTests.Models;

/// <summary>
/// Simulates a network where Discord can't be reached.
/// </summary>
internal sealed class UnreachableDiscordApi : HttpMessageHandler
{
    private readonly TaskCompletionSource _firstRequest = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Completes when the first request is received.
    /// </summary>
    public Task FirstRequest
        => _firstRequest.Task;

    /// <inheritdoc />
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        _firstRequest.TrySetResult();
        cancellationToken.ThrowIfCancellationRequested();

        throw new HttpRequestException("Connection refused");
    }
}
