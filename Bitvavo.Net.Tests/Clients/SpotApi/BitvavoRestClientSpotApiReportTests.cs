// Copyright (c) Bitvavo.Net contributors. Licensed under the MIT License.

using Shouldly;
using Xunit;

namespace Bitvavo.Net.Tests.Clients.SpotApi;

/// <summary>
/// Unit tests for <see cref="BitvavoRestClientSpotApiReport"/> — covers the two MiCA
/// regulatory-reporting endpoints (trades report, order-book report). Both are public
/// endpoints in Bitvavo's documentation: they are sent unsigned and work without
/// credentials. Verifies DTO mapping and the no-credentials case. The wire shape of every call is owned by <c>BitvavoEndpointContracts</c>; these tests assert what the client reads.
/// </summary>
public class BitvavoRestClientSpotApiReportTests
{
    // ── public endpoints ──────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Report_endpoints_work_without_credentials()
    {
        var trades = new StubHttpMessageHandler("[]").RestClient(withCredentials: false).SpotApi.Report;
        var book = new StubHttpMessageHandler("""{"submissionTimestamp":0,"assetCode":"BTC","assetName":"Bitcoin","priceCurrency":"EUR","priceNotation":"MONE","quantityCurrency":"BTC","quantityNotation":"CRYP","venue":"VAVO","tradingSystem":"VAVO","publicationTimestamp":0,"bids":[],"asks":[]}""").RestClient(withCredentials: false).SpotApi.Report;

        (await trades.GetTradesReportAsync("BTC-EUR", ct: TestContext.Current.CancellationToken)).Success.ShouldBeTrue();
        (await book.GetBookReportAsync("BTC-EUR", ct: TestContext.Current.CancellationToken)).Success.ShouldBeTrue();
    }

    // ── GetTradesReportAsync ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetTradesReportAsync_maps_array_response()
    {
        const string json = """
        [
          {
            "tradeId": "tr-1", "transactTimestamp": 1717200000000,
            "assetCode": "BTC", "assetName": "Bitcoin",
            "price": "60000.5", "missingPrice": null, "priceNotation": "MONE", "priceCurrency": "EUR",
            "quantity": "0.25", "quantityCurrency": "BTC", "quantityNotation": "CRYP",
            "venue": "VAVO", "publicationTimestamp": 1717200001000, "publicationVenue": "VAVO"
          }
        ]
        """;
        var report = new StubHttpMessageHandler(json).RestClient().SpotApi.Report;

        var result = await report.GetTradesReportAsync("BTC-EUR", ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        var trades = result.Data.ToList();
        trades.Count.ShouldBe(1);
        trades[0].TradeId.ShouldBe("tr-1");
        trades[0].AssetCode.ShouldBe("BTC");
        trades[0].AssetName.ShouldBe("Bitcoin");
        trades[0].Price.ShouldBe(60000.5m);
        trades[0].PriceNotation.ShouldBe("MONE");
        trades[0].Quantity.ShouldBe(0.25m);
        trades[0].QuantityNotation.ShouldBe("CRYP");
        trades[0].Venue.ShouldBe("VAVO");
        trades[0].PublicationVenue.ShouldBe("VAVO");
    }

    // ── GetBookReportAsync ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetBookReportAsync_maps_bids_and_asks()
    {
        const string json = """
        {
          "submissionTimestamp": 1717200000000,
          "assetCode": "BTC", "assetName": "Bitcoin",
          "priceCurrency": "EUR", "priceNotation": "MONE",
          "quantityCurrency": "BTC", "quantityNotation": "CRYP",
          "venue": "VAVO", "tradingSystem": "VAVO",
          "publicationTimestamp": 1717200001000,
          "bids": [ { "side": "BUYI", "price": "59999", "quantity": "1.5", "numOrders": 3 } ],
          "asks": [ { "side": "SELL", "price": "60001", "quantity": "2.0", "numOrders": 5 } ]
        }
        """;
        var report = new StubHttpMessageHandler(json).RestClient().SpotApi.Report;

        var result = await report.GetBookReportAsync("BTC-EUR", ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        result.Data.AssetCode.ShouldBe("BTC");
        result.Data.Venue.ShouldBe("VAVO");
        result.Data.TradingSystem.ShouldBe("VAVO");
        result.Data.Bids.Count.ShouldBe(1);
        result.Data.Bids[0].Side.ShouldBe("BUYI");
        result.Data.Bids[0].Price.ShouldBe(59999m);
        result.Data.Bids[0].Quantity.ShouldBe(1.5m);
        result.Data.Bids[0].NumOrders.ShouldBe(3);
        result.Data.Asks.Count.ShouldBe(1);
        result.Data.Asks[0].Side.ShouldBe("SELL");
        result.Data.Asks[0].Price.ShouldBe(60001m);
        result.Data.Asks[0].NumOrders.ShouldBe(5);
    }
}
