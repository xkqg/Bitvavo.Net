// Copyright (c) Bitvavo.Net contributors. Licensed under the MIT License.

using Shouldly;
using Xunit;

namespace Bitvavo.Net.Tests.Clients.SpotApi;

/// <summary>
/// Unit tests for <see cref="BitvavoRestClientSpotApiAccount"/> — covers the three
/// signed account-data endpoints (account info, balances, market fees). Mocks the HTTP
/// pipeline via <see cref="StubHttpMessageHandler"/>; verifies DTO mapping for each call. The wire shape of every call is owned by <c>BitvavoEndpointContracts</c>; these tests assert what the client reads.
/// </summary>
public class BitvavoRestClientSpotApiAccountTests
{
    // ── GetAccountInfoAsync ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAccountInfoAsync_maps_fees_and_capabilities()
    {
        const string json = """
        {
          "fees": { "taker": "0.0025", "maker": "0.0015", "volume": "1234.5" },
          "capabilities": ["buy","sell","view","withdraw"]
        }
        """;
        var account = new StubHttpMessageHandler(json).RestClient().SpotApi.Account;

        var result = await account.GetAccountInfoAsync(ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        result.Data.Fees.Taker.ShouldBe(0.0025m);
        result.Data.Fees.Maker.ShouldBe(0.0015m);
        result.Data.Fees.Volume.ShouldBe(1234.5m);
        result.Data.Capabilities.ShouldBe(new[] { "buy", "sell", "view", "withdraw" });
    }

    // ── GetBalancesAsync ──────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetBalancesAsync_maps_array_response()
    {
        const string json = """
        [
          { "symbol": "EUR", "available": "1234.5", "inOrder": "0" },
          { "symbol": "BTC", "available": "0.05", "inOrder": "0.01" }
        ]
        """;
        var account = new StubHttpMessageHandler(json).RestClient().SpotApi.Account;

        var result = await account.GetBalancesAsync(ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        var list = result.Data.ToList();
        list.Count.ShouldBe(2);
        list[0].Symbol.ShouldBe("EUR");
        list[0].Available.ShouldBe(1234.5m);
        list[0].InOrder.ShouldBe(0m);
        list[1].Symbol.ShouldBe("BTC");
        list[1].Available.ShouldBe(0.05m);
        list[1].InOrder.ShouldBe(0.01m);
    }

    // ── GetTradingFeesAsync ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetTradingFeesAsync_maps_tier_volume_taker_maker()
    {
        const string json = """{ "tier": "2", "volume": "5000.5", "taker": "0.0020", "maker": "0.0010" }""";
        var account = new StubHttpMessageHandler(json).RestClient().SpotApi.Account;

        var result = await account.GetTradingFeesAsync(ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        result.Data.Tier.ShouldBe("2");
        result.Data.Volume.ShouldBe(5000.5m);
        result.Data.Taker.ShouldBe(0.0020m);
        result.Data.Maker.ShouldBe(0.0010m);
    }

    // ── ResetCancelOnDisconnectAsync ──────────────────────────────────────────────────────

    [Fact]
    public async Task ResetCancelOnDisconnectAsync_maps_numeric_codGroupId_and_timeOfExpirySeconds()
    {
        // Bitvavo's cancelOrdersAfter response field is timeOfExpirySeconds (Unix SECONDS), not
        // expiresAt — the SDK mapped the wrong name so the deadline silently deserialized to 0.
        var account = new StubHttpMessageHandler("""{"codGroupId":42,"timeOfExpirySeconds":1717209999}""").RestClient().SpotApi.Account;

        var result = await account.ResetCancelOnDisconnectAsync(codGroupId: 42, expiryAfterSeconds: 60, ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        result.Data.CodGroupId.ShouldBe(42);
        result.Data.TimeOfExpirySeconds.ShouldBe(1717209999L);
    }

    // ── GetTransactionHistoryAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetTransactionHistoryAsync_maps_paginated_response()
    {
        const string json = """
        {
          "items": [
            {
              "transactionId": "tx-1", "executedAt": 1704067200000, "type": "buy",
              "priceCurrency": "EUR", "priceAmount": "1500.0",
              "sentCurrency": "EUR", "sentAmount": "750.0",
              "receivedCurrency": "ETH", "receivedAmount": "0.5",
              "feesCurrency": "EUR", "feesAmount": "1.875", "address": null
            }
          ],
          "currentPage": 1, "totalPages": 3, "maxItems": 100
        }
        """;
        var account = new StubHttpMessageHandler(json).RestClient().SpotApi.Account;

        var result = await account.GetTransactionHistoryAsync(ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        result.Data.CurrentPage.ShouldBe(1);
        result.Data.TotalPages.ShouldBe(3);
        result.Data.MaxItems.ShouldBe(100);
        result.Data.Items.Count.ShouldBe(1);
        var entry = result.Data.Items[0];
        entry.TransactionId.ShouldBe("tx-1");
        entry.Type.ShouldBe("buy");
        entry.PriceAmount.ShouldBe(1500.0m);
        entry.SentCurrency.ShouldBe("EUR");
        entry.SentAmount.ShouldBe(750.0m);
        entry.ReceivedCurrency.ShouldBe("ETH");
        entry.ReceivedAmount.ShouldBe(0.5m);
        entry.FeesAmount.ShouldBe(1.875m);
        entry.Address.ShouldBeNull();
    }
}
