// Copyright (c) Bitvavo.Net contributors. Licensed under the MIT License.

using Shouldly;
using Xunit;

namespace Bitvavo.Net.Tests;

/// <summary>Assertions on, and reads of, the requests the <see cref="StubHttpMessageHandler"/> recorded.</summary>
internal static class HttpRequestMessageAssertions
{
    /// <summary>Asserts the request carries the test API key and exactly one 64-character (hex HMAC-SHA256) signature.</summary>
    /// <param name="request">The recorded request.</param>
    public static void ShouldBeSigned(this HttpRequestMessage request)
    {
        request.Headers.GetValues("Bitvavo-Access-Key").ShouldHaveSingleItem().ShouldBe(BitvavoTestCredentials.Key);
        request.Headers.GetValues("Bitvavo-Access-Signature").ShouldHaveSingleItem().Length.ShouldBe(64);
    }

    /// <summary>The body the request carried.</summary>
    /// <param name="request">The recorded request; it must have a body.</param>
    public static async Task<string> BodyAsync(this HttpRequestMessage request)
        => await request.Content!.ReadAsStringAsync(TestContext.Current.CancellationToken);
}
