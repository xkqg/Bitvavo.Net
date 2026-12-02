// Copyright (c) Bitvavo.Net contributors. Licensed under the MIT License.

using Shouldly;
using Xunit;

namespace Bitvavo.Net.Tests.Clients.SpotApi;

/// <summary>
/// Unit tests for <see cref="BitvavoRestClientSpotApiFunding"/> — covers the three
/// signed funding endpoints (deposit address, deposit history, withdrawal history). The wire shape of every call is owned by <c>BitvavoEndpointContracts</c>; these tests assert what the client reads.
/// </summary>
public class BitvavoRestClientSpotApiFundingTests
{
    // ── GetDepositAddressAsync ────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetDepositAddressAsync_maps_crypto_address_response()
    {
        var funding = new StubHttpMessageHandler("""{"address":"bc1qxy2kgdygjrsqtzq2n0yrf2493p83kkfjhx0wlh","paymentId":null}""").RestClient().SpotApi.Funding;

        var result = await funding.GetDepositAddressAsync("BTC", ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        result.Data.Address.ShouldBe("bc1qxy2kgdygjrsqtzq2n0yrf2493p83kkfjhx0wlh");
        result.Data.PaymentReference.ShouldBeNull();
        result.Data.Iban.ShouldBeNull();
        result.Data.Bic.ShouldBeNull();
    }

    [Fact]
    public async Task GetDepositAddressAsync_maps_fiat_iban_response()
    {
        var funding = new StubHttpMessageHandler("""{"iban":"NL12BITV1234567890","bic":"BITVNL2A","paymentId":"REF-123"}""").RestClient().SpotApi.Funding;

        var result = await funding.GetDepositAddressAsync("EUR", ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        result.Data.Iban.ShouldBe("NL12BITV1234567890");
        result.Data.Bic.ShouldBe("BITVNL2A");
        result.Data.PaymentReference.ShouldBe("REF-123");
        result.Data.Address.ShouldBeNull();
    }

    // ── GetDepositHistoryAsync ────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetDepositHistoryAsync_maps_array_response()
    {
        const string json = """
        [
          { "timestamp": 1704067200000, "symbol": "BTC", "amount": "0.05", "address": "bc1q...", "txId": "abc...", "fee": "0", "status": "completed" }
        ]
        """;
        var funding = new StubHttpMessageHandler(json).RestClient().SpotApi.Funding;

        var result = await funding.GetDepositHistoryAsync(ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        var entries = result.Data.ToList();
        entries.Count.ShouldBe(1);
        entries[0].Symbol.ShouldBe("BTC");
        entries[0].Amount.ShouldBe(0.05m);
        entries[0].Address.ShouldBe("bc1q...");
        entries[0].TxId.ShouldBe("abc...");
        entries[0].Fee.ShouldBe(0m);
        entries[0].Status.ShouldBe("completed");
    }

    // ── GetWithdrawalHistoryAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task GetWithdrawalHistoryAsync_maps_array_response()
    {
        const string json = """
        [
          { "timestamp": 1717200000000, "symbol": "EUR", "amount": "100.0", "fee": "0.5", "status": "completed" }
        ]
        """;
        var funding = new StubHttpMessageHandler(json).RestClient().SpotApi.Funding;

        var result = await funding.GetWithdrawalHistoryAsync(ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        var entries = result.Data.ToList();
        entries.Count.ShouldBe(1);
        entries[0].Symbol.ShouldBe("EUR");
        entries[0].Amount.ShouldBe(100.0m);
        entries[0].Fee.ShouldBe(0.5m);
        entries[0].Status.ShouldBe("completed");
    }

    // ── WithdrawAsync ─────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task WithdrawAsync_maps_response_dto()
    {
        var funding = new StubHttpMessageHandler("""{"success":true,"symbol":"BTC","amount":"0.0012"}""").RestClient().SpotApi.Funding;

        var result = await funding.WithdrawAsync(new Bitvavo.Net.Objects.Models.Spot.BitvavoWithdrawRequest(
            Symbol: "BTC", Amount: 0.001m, Address: "bc1q..."), ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        result.Data.Success.ShouldBeTrue();
        result.Data.Symbol.ShouldBe("BTC");
        result.Data.Amount.ShouldBe(0.0012m);
    }
}
