// Copyright (c) Bitvavo.Net contributors. Licensed under the MIT License.

using System.Net;

namespace Bitvavo.Net.Tests;

/// <summary>
/// The network-transport seam of the test suite: an <see cref="HttpMessageHandler"/> that feeds canned JSON responses to the
/// CryptoExchange.Net request pipeline and records every request, so DTO mapping, signing and rate limiting are verified
/// through the real pipeline without hitting api.bitvavo.com. Nothing of the library itself is replaced.
/// </summary>
internal sealed class StubHttpMessageHandler : HttpMessageHandler
{
    public List<HttpRequestMessage> Requests { get; } = new();

    private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

    public StubHttpMessageHandler(string responseJson, HttpStatusCode status = HttpStatusCode.OK)
        : this(_ => Json(responseJson, status))
    { }

    public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
    {
        _responder = responder;
    }

    /// <summary>A response with a JSON body.</summary>
    /// <param name="body">The JSON text of the response body.</param>
    /// <param name="status">The HTTP status code of the response.</param>
    public static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK)
        => new(status) { Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json") };

    /// <summary>A handler that answers every request the way Bitvavo answers a bad signature: HTTP 403 with error code 309.</summary>
    public static StubHttpMessageHandler BadSignature()
        => new("""{"errorCode":309,"error":"The signature is invalid."}""", HttpStatusCode.Forbidden);

    /// <summary>A handler that answers every request the way Bitvavo answers an unknown or no longer active order: HTTP 404 with error code 240.</summary>
    public static StubHttpMessageHandler UnknownOrder()
        => new("""{"errorCode":240,"error":"The order does not exist or is no longer active."}""", HttpStatusCode.NotFound);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        return Task.FromResult(_responder(request));
    }
}
