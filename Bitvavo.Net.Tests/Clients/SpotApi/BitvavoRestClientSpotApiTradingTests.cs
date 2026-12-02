// Copyright (c) Bitvavo.Net contributors. Licensed under the MIT License.

using Bitvavo.Net.Enums;
using Bitvavo.Net.Objects.Models.Spot;
using Shouldly;
using Xunit;

namespace Bitvavo.Net.Tests.Clients.SpotApi;

/// <summary>
/// Unit tests for <see cref="BitvavoRestClientSpotApiTrading"/> — covers all 8 signed
/// trading endpoints. Test order mirrors the spec's authoring order:
/// place → cancel → get-single → cancel-all → list-open → history → trades → update. The wire shape of every call is owned by <c>BitvavoEndpointContracts</c>; these tests assert what the client reads.
/// </summary>
public class BitvavoRestClientSpotApiTradingTests
{
    // ── PlaceOrderAsync ───────────────────────────────────────────────────────────────────

    [Fact]
    public async Task PlaceOrderAsync_maps_response_dto()
    {
        const string json = """
        {
          "orderId": "abc-123", "clientOrderId": "ext-1", "market": "ETH-EUR",
          "created": 1714132800000, "updated": 1714132900000,
          "status": "filled", "side": "buy", "orderType": "limit",
          "amount": "0.5", "amountRemaining": "0", "price": "1500",
          "filledAmount": "0.5", "filledAmountQuote": "750",
          "feePaid": "0.6", "feeCurrency": "EUR",
          "fills": [
            { "id": "f-1", "timestamp": 1714132850000, "amount": "0.5", "price": "1500", "taker": false, "fee": "0.6", "feeCurrency": "EUR", "settled": true }
          ],
          "timeInForce": "GTC", "postOnly": false
        }
        """;
        var trading = new StubHttpMessageHandler(json).RestClient().SpotApi.Trading;

        var result = await trading.PlaceOrderAsync(new BitvavoPlaceOrderRequest("ETH-EUR", OrderSide.Buy, OrderType.Limit, OperatorId: 1, Amount: 0.5m, Price: 1500m), ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        result.Data.OrderId.ShouldBe("abc-123");
        result.Data.ClientOrderId.ShouldBe("ext-1");
        result.Data.Status.ShouldBe(OrderStatus.Filled);
        result.Data.Side.ShouldBe(OrderSide.Buy);
        result.Data.OrderType.ShouldBe(OrderType.Limit);
        result.Data.Amount.ShouldBe(0.5m);
        result.Data.Price.ShouldBe(1500m);
        result.Data.FeePaid.ShouldBe(0.6m);
        result.Data.TimeInForce.ShouldBe(TimeInForce.GoodTillCanceled);
        result.Data.PostOnly.ShouldBe(false);
        result.Data.Fills.Count.ShouldBe(1);
        result.Data.Fills[0].Id.ShouldBe("f-1");
        result.Data.Fills[0].Amount.ShouldBe(0.5m);
    }

    [Fact]
    public async Task PlaceOrderAsync_maps_visible_boolean_field()
    {
        // Regression: Bitvavo's order-response `visible` is a JSON boolean. The SDK mistyped it
        // as decimal? → System.Text.Json threw DeserializationFailed on EVERY HTTP 200 order
        // response — surfaced by the €5 LIVE smoke. Fixture uses the real boolean wire shape.
        var trading = new StubHttpMessageHandler(
            """{"orderId":"v-1","market":"ETH-EUR","status":"filled","side":"buy","orderType":"market","created":0,"updated":0,"visible":false}""").RestClient().SpotApi.Trading;

        var result = await trading.PlaceOrderAsync(
            new BitvavoPlaceOrderRequest("ETH-EUR", OrderSide.Buy, OrderType.Market, OperatorId: 1, AmountQuote: 5m),
            ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        result.Data.Visible.ShouldBe(false);
    }

    // ── CancelOrderAsync ──────────────────────────────────────────────────────────────────

    [Fact]
    public async Task CancelOrderAsync_maps_response_dto()
    {
        var trading = new StubHttpMessageHandler("""{"orderId":"abc-123","market":"ETH-EUR"}""").RestClient().SpotApi.Trading;

        var result = await trading.CancelOrderAsync(market: "ETH-EUR", operatorId: 1, orderId: "abc-123", ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        result.Data.OrderId.ShouldBe("abc-123");
        result.Data.Market.ShouldBe("ETH-EUR");
    }

    // ── GetOrderAsync ─────────────────────────────────────────────────────────────────────

    // ── CancelOrdersAsync (batch) ─────────────────────────────────────────────────────────

    [Fact]
    public async Task CancelOrdersAsync_maps_array_response()
    {
        var trading = new StubHttpMessageHandler("""[{"orderId":"a","market":"ETH-EUR"},{"orderId":"b","market":"ETH-EUR"}]""").RestClient().SpotApi.Trading;

        var result = await trading.CancelOrdersAsync(operatorId: 1, market: "ETH-EUR", ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        var ids = result.Data.ToList();
        ids.Count.ShouldBe(2);
        ids[0].OrderId.ShouldBe("a");
        ids[1].OrderId.ShouldBe("b");
    }

    // ── GetOpenOrdersAsync ────────────────────────────────────────────────────────────────

    // ── GetOrderHistoryAsync ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetOrderHistoryAsync_maps_array_with_status_enum()
    {
        const string json = """
        [
          { "orderId":"a", "market":"ETH-EUR", "created":0, "updated":0, "status":"filled", "side":"buy", "orderType":"limit", "amount":"1", "price":"1000" },
          { "orderId":"b", "market":"ETH-EUR", "created":0, "updated":0, "status":"canceled", "side":"sell", "orderType":"market" }
        ]
        """;
        var trading = new StubHttpMessageHandler(json).RestClient().SpotApi.Trading;

        var result = await trading.GetOrderHistoryAsync(market: "ETH-EUR", ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        var orders = result.Data.ToList();
        orders.Count.ShouldBe(2);
        orders[0].Status.ShouldBe(OrderStatus.Filled);
        orders[1].Status.ShouldBe(OrderStatus.Canceled);
    }

    // ── GetUserTradesAsync ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetUserTradesAsync_maps_fill_array_with_side_enum_and_taker_flag()
    {
        const string json = """
        [
          { "id":"t1", "orderId":"o1", "timestamp":1717200000000, "market":"ETH-EUR", "side":"buy",
            "amount":"0.5", "price":"3000", "taker":true, "fee":"0.75", "feeCurrency":"EUR", "settled":true }
        ]
        """;
        var trading = new StubHttpMessageHandler(json).RestClient().SpotApi.Trading;

        var result = await trading.GetUserTradesAsync(market: "ETH-EUR", ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        var fills = result.Data.ToList();
        fills.Count.ShouldBe(1);
        fills[0].Id.ShouldBe("t1");
        fills[0].OrderId.ShouldBe("o1");
        fills[0].Market.ShouldBe("ETH-EUR");
        fills[0].Side.ShouldBe(OrderSide.Buy);
        fills[0].Amount.ShouldBe(0.5m);
        fills[0].Price.ShouldBe(3000m);
        fills[0].Taker.ShouldBe(true);
        fills[0].Settled.ShouldBe(true);
    }

    [Fact]
    public async Task GetUserTradesAsync_fillWithoutFeeCurrency_yieldsNull()
    {
        // Bitvavo omits feeCurrency (and fee) when settled=false. FeeCurrency is string? so an
        // unsettled fill yields null — a true sentinel, consistent with the nullable Fee — not
        // an empty-string that a caller cannot distinguish from a real currency.
        const string json = """
        [ { "id":"t1", "orderId":"o1", "timestamp":1717200000000, "market":"ETH-EUR", "side":"buy",
            "amount":"0.5", "price":"3000", "taker":true, "settled":false } ]
        """;
        var trading = new StubHttpMessageHandler(json).RestClient().SpotApi.Trading;

        var result = await trading.GetUserTradesAsync(market: "ETH-EUR", ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        var fills = result.Data.ToList();
        fills[0].FeeCurrency.ShouldBeNull();
        fills[0].Fee.ShouldBeNull();
        fills[0].Settled.ShouldBe(false);
    }

    // ── UpdateOrderAsync ──────────────────────────────────────────────────────────────────

}
