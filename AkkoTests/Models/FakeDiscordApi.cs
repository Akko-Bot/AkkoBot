using System.Net;
using System.Text;

namespace AkkoTests.Models;

/// <summary>
/// Replaces Discord's REST API.
/// </summary>
/// <param name="failures">The status codes to respond with before requests start to succeed.</param>
internal sealed class FakeDiscordApi(params HttpStatusCode[] failures) : HttpMessageHandler
{
    private readonly Queue<HttpStatusCode> _failures = new(failures);

    /// <inheritdoc />
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (_failures.TryDequeue(out var statusCode))
            return Task.FromResult(CreateResponse(request, statusCode, """{ "message": "Failure", "code": 0 }"""));

        var path = request.RequestUri!.AbsolutePath;
        var json = path switch
        {
            _ when path.EndsWith("/users/@me", StringComparison.Ordinal) => """{ "id": "1", "username": "Akko", "discriminator": "0", "bot": true }""",
            _ when path.EndsWith("/applications/@me", StringComparison.Ordinal) => """{ "id": "1", "name": "Akko", "description": "", "owner": { "id": "2", "username": "Kotz", "discriminator": "0" } }""",
            _ when path.EndsWith("/messages", StringComparison.Ordinal) => """{ "id": "40", "channel_id": "20", "type": 0, "content": "", "author": { "id": "1", "username": "Akko", "discriminator": "0", "bot": true } }""",
            _ => "[]"
        };

        return Task.FromResult(CreateResponse(request, HttpStatusCode.OK, json));
    }

    /// <summary>
    /// Creates a response to a request.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="statusCode">The status code of the response.</param>
    /// <param name="json">The content of the response.</param>
    /// <returns>The response.</returns>
    private static HttpResponseMessage CreateResponse(HttpRequestMessage request, HttpStatusCode statusCode, string json)
        => new(statusCode) { RequestMessage = request, Content = new StringContent(json, Encoding.UTF8, "application/json") };
}
