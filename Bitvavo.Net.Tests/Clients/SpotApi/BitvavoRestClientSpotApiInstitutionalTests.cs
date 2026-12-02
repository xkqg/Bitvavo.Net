// Copyright (c) Bitvavo.Net contributors. Licensed under the MIT License.

using Bitvavo.Net.Enums;
using Bitvavo.Net.Objects.Models.Spot;
using Shouldly;
using Xunit;

namespace Bitvavo.Net.Tests.Clients.SpotApi;

/// <summary>
/// Unit tests for <see cref="BitvavoRestClientSpotApiInstitutional"/> — covers all 10
/// institutional endpoints (subaccount CRUD, transfers, per-subaccount balance / history /
/// open-orders, and subaccount order cancellation). Verifies DTO mapping. The wire shape of every call is owned by <c>BitvavoEndpointContracts</c>; these tests assert what the client reads.
/// </summary>
public class BitvavoRestClientSpotApiInstitutionalTests
{
    // ── CreateSubaccountAsync ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateSubaccountAsync_maps_response_dto()
    {
        var inst = new StubHttpMessageHandler("""{"id":"sub-42","type":"spot","status":"open","label":"Algo"}""").RestClient().SpotApi.Institutional;

        var result = await inst.CreateSubaccountAsync(label: "Algo", ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        result.Data.Id.ShouldBe("sub-42");
        result.Data.Type.ShouldBe("spot");
        result.Data.Status.ShouldBe("open");
        result.Data.Label.ShouldBe("Algo");
    }

    // ── GetSubaccountsAsync ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetSubaccountsAsync_maps_paginated_response()
    {
        const string json = """
        {
          "items": [ { "id": "s1", "type": "spot", "status": "open", "label": "A" },
                     { "id": "s2", "type": "margin", "status": "closed", "label": null } ],
          "currentPage": 1, "totalPages": 4, "maxItems": 50
        }
        """;
        var inst = new StubHttpMessageHandler(json).RestClient().SpotApi.Institutional;

        var result = await inst.GetSubaccountsAsync(ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        result.Data.CurrentPage.ShouldBe(1);
        result.Data.TotalPages.ShouldBe(4);
        result.Data.Items.Count.ShouldBe(2);
        result.Data.Items[0].Id.ShouldBe("s1");
        result.Data.Items[1].Type.ShouldBe("margin");
        result.Data.Items[1].Label.ShouldBeNull();
    }

    // ── CreateTransferAsync ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateTransferAsync_maps_response_dto()
    {
        var inst = new StubHttpMessageHandler("""{"transferId":"t-9","clientRequestId":"c-9","subaccountId":"sub-2","direction":"subToMaster","symbol":"BTC","amount":"0.5","status":"completed","createdAt":1717200000000}""").RestClient().SpotApi.Institutional;

        var result = await inst.CreateTransferAsync(new BitvavoCreateTransferRequest(
            SubaccountId: "sub-2", Direction: SubaccountTransferDirection.SubToMaster, Symbol: "BTC", Amount: 0.5m, ClientRequestId: "c-9"), ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        result.Data.TransferId.ShouldBe("t-9");
        result.Data.ClientRequestId.ShouldBe("c-9");
        result.Data.Direction.ShouldBe("subToMaster");
        result.Data.Symbol.ShouldBe("BTC");
        result.Data.Amount.ShouldBe(0.5m);
        result.Data.Status.ShouldBe("completed");
    }

    // ── GetTransferAsync ──────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetTransferAsync_maps_response_dto()
    {
        var inst = new StubHttpMessageHandler("""{"transferId":"t-1","subaccountId":"sub-3","direction":"masterToSub","symbol":"ETH","amount":"2.5","status":"completed","createdAt":1717200000000}""").RestClient().SpotApi.Institutional;

        var result = await inst.GetTransferAsync("t-1", ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        result.Data.TransferId.ShouldBe("t-1");
        result.Data.SubaccountId.ShouldBe("sub-3");
        result.Data.Symbol.ShouldBe("ETH");
        result.Data.Amount.ShouldBe(2.5m);
    }

    // ── GetTransfersAsync ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetTransfersAsync_maps_list_response()
    {
        const string json = """
        {
          "items": [ { "transferId": "t-1", "subaccountId": "sub-1", "direction": "masterToSub", "symbol": "EUR", "amount": "100", "status": "completed", "createdAt": 1717200000000 } ],
          "start": 1704067200000, "end": 1704153600000, "limit": 25
        }
        """;
        var inst = new StubHttpMessageHandler(json).RestClient().SpotApi.Institutional;

        var result = await inst.GetTransfersAsync(subaccountId: "sub-1", ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        result.Data.Limit.ShouldBe(25);
        result.Data.Items.Count.ShouldBe(1);
        result.Data.Items[0].TransferId.ShouldBe("t-1");
        result.Data.Items[0].Amount.ShouldBe(100m);
    }

    // ── GetSubaccountBalancesAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetSubaccountBalancesAsync_maps_balances_array()
    {
        const string json = """
        { "balances": [ { "symbol": "EUR", "available": "1000.0", "inOrder": "0" },
                        { "symbol": "BTC", "available": "0.5", "inOrder": "0.1" } ] }
        """;
        var inst = new StubHttpMessageHandler(json).RestClient().SpotApi.Institutional;

        var result = await inst.GetSubaccountBalancesAsync(subaccountId: "sub-1", ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        result.Data.Balances.Count.ShouldBe(2);
        result.Data.Balances[0].Symbol.ShouldBe("EUR");
        result.Data.Balances[0].Available.ShouldBe(1000.0m);
        result.Data.Balances[1].Symbol.ShouldBe("BTC");
        result.Data.Balances[1].InOrder.ShouldBe(0.1m);
    }

    // ── GetSubaccountTransactionHistoryAsync ──────────────────────────────────────────────

    [Fact]
    public async Task GetSubaccountTransactionHistoryAsync_maps_paginated_response()
    {
        const string json = """
        {
          "items": [ { "transactionId": "tx-1", "executedAt": 1704067200000, "type": "deposit",
                       "receivedCurrency": "EUR", "receivedAmount": "500" } ],
          "currentPage": 1, "totalPages": 2, "maxItems": 100
        }
        """;
        var inst = new StubHttpMessageHandler(json).RestClient().SpotApi.Institutional;

        var result = await inst.GetSubaccountTransactionHistoryAsync(subaccountId: "sub-1", ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        result.Data.TotalPages.ShouldBe(2);
        result.Data.Items.Count.ShouldBe(1);
        result.Data.Items[0].TransactionId.ShouldBe("tx-1");
        result.Data.Items[0].Type.ShouldBe("deposit");
        result.Data.Items[0].ReceivedAmount.ShouldBe(500m);
    }

    // ── GetSubaccountOpenOrdersAsync ──────────────────────────────────────────────────────

    [Fact]
    public async Task GetSubaccountOpenOrdersAsync_maps_order_array()
    {
        const string json = """
        [ { "orderId": "o-1", "market": "BTC-EUR", "created": 0, "updated": 0, "status": "new", "side": "buy", "orderType": "limit", "amount": "1", "price": "60000" } ]
        """;
        var inst = new StubHttpMessageHandler(json).RestClient().SpotApi.Institutional;

        var result = await inst.GetSubaccountOpenOrdersAsync(subaccountId: "sub-1", ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        var orders = result.Data.ToList();
        orders.Count.ShouldBe(1);
        orders[0].OrderId.ShouldBe("o-1");
        orders[0].Status.ShouldBe(OrderStatus.New);
    }

    // ── CancelSubaccountOrderAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task CancelSubaccountOrderAsync_maps_response_dto()
    {
        var inst = new StubHttpMessageHandler("""{"orderId":"o-99","market":"BTC-EUR"}""").RestClient().SpotApi.Institutional;

        var result = await inst.CancelSubaccountOrderAsync(new BitvavoSubaccountCancelOrderRequest(
            Market: "BTC-EUR", OrderId: "o-99", OperatorId: 1), ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        result.Data.OrderId.ShouldBe("o-99");
    }

    // ── CancelSubaccountOrdersAsync ───────────────────────────────────────────────────────

    [Fact]
    public async Task CancelSubaccountOrdersAsync_maps_array_response()
    {
        var inst = new StubHttpMessageHandler("""[{"orderId":"a"},{"orderId":"b"}]""").RestClient().SpotApi.Institutional;

        var result = await inst.CancelSubaccountOrdersAsync(operatorId: 1, ct: TestContext.Current.CancellationToken);

        result.Success.ShouldBeTrue();
        var ids = result.Data.ToList();
        ids.Count.ShouldBe(2);
        ids[0].OrderId.ShouldBe("a");
        ids[1].OrderId.ShouldBe("b");
    }
}
