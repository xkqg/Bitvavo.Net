// Copyright (c) Bitvavo.Net contributors. Licensed under the MIT License.

using Bitvavo.Net.Clients.SpotApi;
using Bitvavo.Net.Objects.Internal;
using CryptoExchange.Net.Authentication;
using CryptoExchange.Net.Objects;
using Shouldly;
using Xunit;

namespace Bitvavo.Net.Tests;

/// <summary>
/// Unit tests for <see cref="BitvavoAuthenticationProvider"/> — covers the canonical
/// signing-string construction (timestamp + method + url + body), HMAC-SHA256 hex
/// signature, the four required headers, body-pinning for POST/PUT, and the
/// <c>ReceiveWindowMs</c> override.
/// </summary>
public class BitvavoAuthenticationProviderTests
{
    private readonly record struct AuthProviderContext(BitvavoAuthenticationProvider Provider, BitvavoRestClientSpotApi ApiClient);

    // ── helpers ───────────────────────────────────────────────────────────────────────────

    private static AuthProviderContext CreateProvider(int receiveWindowMs = 10_000)
    {
        var client = new StubHttpMessageHandler("{}").RestClient();
        var apiClient = (BitvavoRestClientSpotApi)client.SpotApi;
        var provider = new BitvavoAuthenticationProvider(new BitvavoCredentials(BitvavoTestCredentials.Key, BitvavoTestCredentials.Secret), receiveWindowMs);
        return new AuthProviderContext(provider, apiClient);
    }

    /// <summary>
    /// A request configuration as the framework hands it to the provider. <paramref name="position"/> defaults to the
    /// framework's own rule: POST and PUT carry their parameters in the body, every other verb in the URI.
    /// </summary>
    private static RestRequestConfiguration BuildConfig(
        string path,
        HttpMethod method,
        bool authenticated,
        Parameters? query = null,
        Parameters? body = null,
        HttpMethodParameterPosition? position = null)
    {
        var def = new RequestDefinition("https://api.bitvavo.com", path, method) { Authenticated = authenticated };
        return new RestRequestConfiguration(
            def,
            query ?? new Parameters(ParameterSerializationSettings.Default),
            body ?? new Parameters(ParameterSerializationSettings.Default),
            new Dictionary<string, string>(),
            position ?? (method == HttpMethod.Post || method == HttpMethod.Put ? HttpMethodParameterPosition.InBody : HttpMethodParameterPosition.InUri),
            RequestBodyFormat.Json);
    }

    private static BitvavoSocketClientSpotApi CreateSocketApi()
    {
        var client = RecordingSocketFactory.NewClient(BitvavoTestCredentials.Key);
        return (BitvavoSocketClientSpotApi)client.SpotApi;
    }

    // ── tests ─────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void ProcessRequest_does_nothing_when_not_authenticated()
    {
        var (provider, apiClient) = CreateProvider();
        var cfg = BuildConfig("v2/account", HttpMethod.Get, authenticated: false);

        provider.ProcessRequest(apiClient, cfg);

        cfg.Headers!.Count.ShouldBe(0);
        cfg.GetBodyContent().ShouldBeNull();
    }

    [Fact]
    public void Credentials_without_a_spot_credential_give_a_provider_with_an_empty_key()
    {
        var provider = new BitvavoAuthenticationProvider(new BitvavoCredentials());

        provider.Key.ShouldBe(string.Empty);
    }

    [Fact]
    public void ProcessRequest_signs_the_url_only_for_a_body_request_without_body_parameters()
    {
        var (provider, apiClient) = CreateProvider();
        var cfg = BuildConfig("v2/cancelOrdersAfter", HttpMethod.Post, authenticated: true);

        provider.ProcessRequest(apiClient, cfg);

        var timestamp = cfg.Headers!["Bitvavo-Access-Timestamp"];
        cfg.Headers["Bitvavo-Access-Signature"].ShouldBe(BitvavoTestCredentials.Sign(timestamp + "POST/v2/cancelOrdersAfter"));
        cfg.GetBodyContent().ShouldBeNull();
    }

    [Fact]
    public void ProcessRequest_writes_four_headers_with_correct_key_value()
    {
        var (provider, apiClient) = CreateProvider();
        var cfg = BuildConfig("v2/account", HttpMethod.Get, authenticated: true);

        provider.ProcessRequest(apiClient, cfg);

        cfg.Headers!.Keys.ShouldContain("Bitvavo-Access-Key");
        cfg.Headers!.Keys.ShouldContain("Bitvavo-Access-Signature");
        cfg.Headers!.Keys.ShouldContain("Bitvavo-Access-Timestamp");
        cfg.Headers!.Keys.ShouldContain("Bitvavo-Access-Window");
        cfg.Headers!["Bitvavo-Access-Key"].ShouldBe(BitvavoTestCredentials.Key);
    }

    [Theory]
    [InlineData(10_000)]
    [InlineData(60_000)]
    public void ProcessRequest_window_defaults_to_10000_and_honours_options_override(int receiveWindowMs)
    {
        var (provider, apiClient) = CreateProvider(receiveWindowMs);
        var cfg = BuildConfig("v2/account", HttpMethod.Get, authenticated: true);

        provider.ProcessRequest(apiClient, cfg);

        cfg.Headers!["Bitvavo-Access-Window"].ShouldBe(receiveWindowMs.ToString());
    }

    /// <summary>
    /// Defensive: a GET or DELETE must sign with an empty body even if the framework accidentally populates
    /// <c>BodyParameters</c> - Bitvavo's spec is "body = empty for GET/DELETE" when the parameters travel in the URI.
    /// </summary>
    [Theory]
    [InlineData("GET", "v2/account")]
    [InlineData("DELETE", "v2/order")]
    public void ProcessRequest_uses_empty_body_for_GET_and_DELETE_even_if_BodyParameters_non_empty(string verb, string path)
    {
        var (provider, apiClient) = CreateProvider();
        var stowaway = new Parameters(ParameterSerializationSettings.Default);
        stowaway.Add("dummy", "x");
        var cfg = BuildConfig(path, new HttpMethod(verb), authenticated: true, body: stowaway);

        provider.ProcessRequest(apiClient, cfg);

        var ts = cfg.Headers!["Bitvavo-Access-Timestamp"];
        cfg.Headers!["Bitvavo-Access-Signature"].ShouldBe(BitvavoTestCredentials.Sign(ts + verb + "/" + path));
        cfg.GetBodyContent().ShouldBeNull();
    }

    // ── BuildSocketAuth (signed WebSocket handshake) ──────────────────────────────────────

    [Fact]
    public void BuildSocketAuth_returns_action_authenticate_with_key_and_default_window()
    {
        var provider = new BitvavoAuthenticationProvider(new BitvavoCredentials(BitvavoTestCredentials.Key, BitvavoTestCredentials.Secret));

        var msg = provider.BuildSocketAuth(CreateSocketApi());

        msg["action"].ShouldBe("authenticate");
        msg["key"].ShouldBe(BitvavoTestCredentials.Key);
        msg["window"].ShouldBe(10_000);
        msg.ContainsKey("timestamp").ShouldBeTrue();
        msg.ContainsKey("signature").ShouldBeTrue();
    }

    [Fact]
    public void BuildSocketAuth_honours_explicit_window_override()
    {
        var provider = new BitvavoAuthenticationProvider(new BitvavoCredentials(BitvavoTestCredentials.Key, BitvavoTestCredentials.Secret), receiveWindowMs: 30_000);
        var socketApi = CreateSocketApi();

        var defaultMsg = provider.BuildSocketAuth(socketApi);
        var overrideMsg = provider.BuildSocketAuth(socketApi, receiveWindowMs: 60_000);

        defaultMsg["window"].ShouldBe(30_000);
        overrideMsg["window"].ShouldBe(60_000);
    }

    /// <summary>
    /// The WebSocket authenticate frame signs the same server-aligned time REST signing uses: CryptoExchange.Net's one
    /// timestamp source, shifted by the API client's time offset. A local clock that runs ahead of Bitvavo's therefore still
    /// lands inside the receive window of the <c>authenticate</c> action. No clock stand-in: the offset is registered the way
    /// the framework does it (<c>UpdateTimeOffset</c>), then read back.
    /// </summary>
    [Fact]
    public void Socket_auth_timestamp_uses_the_time_offset()
    {
        var provider = new BitvavoAuthenticationProvider(new BitvavoCredentials(BitvavoTestCredentials.Key, BitvavoTestCredentials.Secret));
        var socketApi = CreateSocketApi();
        socketApi.UpdateTimeOffset(DateTime.UtcNow.AddSeconds(-45));
        var offset = socketApi.GetTimeOffset();
        offset.ShouldNotBeNull();
        offset!.Value.ShouldNotBe(TimeSpan.Zero);

        var before = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var msg = provider.BuildSocketAuth(socketApi);
        var after = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        // The 5 ms slack covers the millisecond truncation of the unix conversion; a missing offset is ~45 000 ms off.
        var shift = (long)offset.Value.TotalMilliseconds;
        ((long)msg["timestamp"]).ShouldBeInRange(before - shift - 5, after - shift + 5);
        msg["signature"].ShouldBe(BitvavoTestCredentials.Sign(msg["timestamp"] + "GET/v2/websocket"));
    }

    /// <summary>
    /// The two signature examples Bitvavo publishes (REST introduction "Create a signature", WebSocket introduction
    /// "Step 1: Create a signature"; secret <c>bitvavo</c> in both). The vendor's own numbers are the oracle — no clock
    /// and no stand-in: the pure payload signer is called directly.
    /// </summary>
    [Theory]
    [InlineData("1548172481125POST/v2/order{\"market\":\"BTC-EUR\",\"side\":\"buy\",\"price\":\"5000\",\"amount\":\"1.23\",\"orderType\":\"limit\"}", "44d022723a20973a18f7ee97398b9fdd405d2d019c8d39e24b8cc0dcb39ca016")]
    [InlineData("1548175200641GET/v2/websocket", "653fc0505431c63a043273da4bd2f0927eae83948d796084f313e5d1131b0d6f")]
    public void Sign_matches_the_signature_vectors_published_in_the_Bitvavo_docs(string payload, string expectedSignature)
    {
        var provider = new BitvavoAuthenticationProvider(new BitvavoCredentials("any-key", "bitvavo"));

        provider.Sign(payload).ShouldBe(expectedSignature);
    }
}
