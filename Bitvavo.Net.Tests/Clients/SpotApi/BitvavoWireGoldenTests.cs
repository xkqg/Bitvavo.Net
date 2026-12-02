// Copyright (c) Bitvavo.Net contributors. Licensed under the MIT License.

using Shouldly;
using Xunit;

namespace Bitvavo.Net.Tests.Clients.SpotApi;

/// <summary>
/// Wire goldens: for every REST endpoint the library exposes, the exact HTTP request that leaves the client
/// (method, path + query, JSON body) and — for signed endpoints — that the <c>Bitvavo-Access-Signature</c> equals
/// HMAC-SHA256(secret, timestamp + METHOD + path-and-query + body) recomputed FROM THE SENT REQUEST. Baseline =
/// what 0.4.0 on CryptoExchange.Net 11.1.1 sent (measured 2026-10-05); the CE.Net 13 port must not change a byte.
/// Bitvavo signs the body of every non-GET request (docs: "for every other method, the request body as a string").
/// </summary>
public class BitvavoWireGoldenTests
{
    public static IEnumerable<object[]> CaseNames() => BitvavoEndpointContracts.All.Select(c => new object[] { c.Name });

    [Theory]
    [MemberData(nameof(CaseNames))]
    public async Task Endpoint_sends_the_golden_request_and_signs_exactly_what_it_sends(string name)
    {
        var wire = BitvavoEndpointContracts.All.Single(c => c.Name == name);
        var handler = new StubHttpMessageHandler("[]");
        var client = handler.RestClient();

        await wire.Call(client.SpotApi);

        var request = handler.Requests.ShouldHaveSingleItem();
        request.Method.Method.ShouldBe(wire.Method);
        request.RequestUri!.PathAndQuery.ShouldBe(wire.PathAndQuery);
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        body.ShouldBe(wire.Body);
        if (wire.Body.Length == 0)
        {
            request.Content.ShouldBeNull();
        }
        else
        {
            request.Content!.Headers.ContentType!.MediaType.ShouldBe("application/json");
        }

        request.Headers.TryGetValues("Bitvavo-Access-Signature", out var signatures).ShouldBe(wire.Signed);
        if (!wire.Signed)
        {
            return;
        }

        request.Headers.GetValues("Bitvavo-Access-Key").ShouldHaveSingleItem().ShouldBe(BitvavoTestCredentials.Key);
        var timestamp = request.Headers.GetValues("Bitvavo-Access-Timestamp").Single();
        var expected = BitvavoTestCredentials.Sign(timestamp + wire.Method + request.RequestUri.PathAndQuery + body);
        signatures!.Single().ShouldBe(expected);
    }
}
