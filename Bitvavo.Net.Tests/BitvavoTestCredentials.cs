// Copyright (c) Bitvavo.Net contributors. Licensed under the MIT License.

using System.Security.Cryptography;
using System.Text;

namespace Bitvavo.Net.Tests;

/// <summary>The API credentials every signed test request uses, and the signature they must produce.</summary>
internal static class BitvavoTestCredentials
{
    /// <summary>The API key of the test credentials.</summary>
    public const string Key = "test-key";

    /// <summary>The API secret of the test credentials.</summary>
    public const string Secret = "test-secret";

    /// <summary>The signature Bitvavo expects for a payload: the lowercase hex HMAC-SHA256 of the payload under the secret.</summary>
    /// <param name="payload">The text that is signed (timestamp + method + path + body).</param>
    /// <param name="secret">The API secret to sign with; the test secret by default.</param>
    public static string Sign(string payload, string secret = Secret)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
    }
}
