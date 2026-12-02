// Copyright (c) Bitvavo.Net contributors. Licensed under the MIT License.

using Bitvavo.Net.Interfaces.Clients.SpotApi;
using CryptoExchange.Net.Objects;
using CryptoExchange.Net.Objects.Errors;
using CryptoExchange.Net.SharedApis;
using Shouldly;
using Xunit;
using static Bitvavo.Net.Tests.BitvavoSharedTestData;

namespace Bitvavo.Net.Tests.Clients.SpotApi.SharedApi;

/// <summary>
/// The rules every Shared REST capability follows, each proved once over the capability matrix instead of once per capability: a
/// signed capability without credentials, a capability that changes orders without an <c>OperatorId</c>, a symbol that is not spot,
/// and a server error. A row is one capability, called with a request that is valid except for the one thing the rule is about.
/// What a capability reads and sends is proved by the test class of its own area.
/// </summary>
public class BitvavoSharedCapabilityPolicyTests
{
    private const string OrderId = "ord-1";

    private const string ClientOrderId = "11111111-1111-1111-1111-111111111111";

    /// <summary>One capability of the REST Shared API, called through the real request pipeline.</summary>
    /// <param name="Name">The capability, as the theory row names it.</param>
    /// <param name="Call">Calls the capability on a client and answers its result.</param>
    private sealed record CapabilityCall(string Name, Func<IBitvavoRestClientSpotSharedApi, Task<IHttpResult>> Call)
    {
        /// <summary>A call of a capability whatever its result type is.</summary>
        /// <typeparam name="TResult">The result type of the capability.</typeparam>
        /// <param name="name">The capability, as the theory row names it.</param>
        /// <param name="call">Calls the capability on a client.</param>
        public static CapabilityCall Of<TResult>(string name, Func<IBitvavoRestClientSpotSharedApi, Task<TResult>> call)
            where TResult : IHttpResult
            => new(name, async api => await call(api).ConfigureAwait(false));
    }

    // ── the capability matrix ────────────────────────────────────────────────────────────

    private const string GetBalances = nameof(IBitvavoRestClientSpotSharedApi.GetBalancesAsync);
    private const string GetFees = nameof(IBitvavoRestClientSpotSharedApi.GetFeesAsync);
    private const string GetLedger = nameof(IBitvavoRestClientSpotSharedApi.GetLedgerAsync);
    private const string GetDepositAddresses = nameof(IBitvavoRestClientSpotSharedApi.GetDepositAddressesAsync);
    private const string GetDepositHistory = nameof(IBitvavoRestClientSpotSharedApi.GetDepositHistoryAsync);
    private const string GetWithdrawalHistory = nameof(IBitvavoRestClientSpotSharedApi.GetWithdrawalHistoryAsync);
    private const string Withdraw = nameof(IBitvavoRestClientSpotSharedApi.WithdrawAsync);
    private const string CancelAllOrders = nameof(IBitvavoRestClientSpotSharedApi.CancelAllSpotOrdersAsync);
    private const string CancelAllSymbolOrders = nameof(IBitvavoRestClientSpotSharedApi.CancelAllSpotSymbolOrdersAsync);
    private const string EditOrder = nameof(IBitvavoRestClientSpotSharedApi.EditSpotOrderAsync);
    private const string EditOrderByClientOrderId = nameof(IBitvavoRestClientSpotSharedApi.EditSpotOrderByClientOrderIdAsync);
    private const string PlaceTriggerOrder = nameof(IBitvavoRestClientSpotSharedApi.PlaceSpotTriggerOrderAsync);
    private const string GetTriggerOrder = nameof(IBitvavoRestClientSpotSharedApi.GetSpotTriggerOrderAsync);
    private const string CancelTriggerOrder = nameof(IBitvavoRestClientSpotSharedApi.CancelSpotTriggerOrderAsync);
    private const string PlaceOrder = nameof(IBitvavoRestClientSpotSharedApi.PlaceSpotOrderAsync);
    private const string GetOrder = nameof(IBitvavoRestClientSpotSharedApi.GetSpotOrderAsync);
    private const string GetOrderByClientOrderId = nameof(IBitvavoRestClientSpotSharedApi.GetSpotOrderByClientOrderIdAsync);
    private const string GetOpenOrders = nameof(IBitvavoRestClientSpotSharedApi.GetOpenSpotOrdersAsync);
    private const string GetClosedOrders = nameof(IBitvavoRestClientSpotSharedApi.GetClosedSpotOrdersAsync);
    private const string GetOrderTrades = nameof(IBitvavoRestClientSpotSharedApi.GetSpotOrderTradesAsync);
    private const string GetUserTradeHistory = nameof(IBitvavoRestClientSpotSharedApi.GetSpotUserTradeHistoryAsync);
    private const string CancelOrder = nameof(IBitvavoRestClientSpotSharedApi.CancelSpotOrderAsync);
    private const string CancelOrderByClientOrderId = nameof(IBitvavoRestClientSpotSharedApi.CancelSpotOrderByClientOrderIdAsync);
    private const string GetSpotSymbols = nameof(IBitvavoRestClientSpotSharedApi.GetSpotSymbolsAsync);
    private const string GetTicker = nameof(IBitvavoRestClientSpotSharedApi.GetTickerAsync);
    private const string GetAllTickers = nameof(IBitvavoRestClientSpotSharedApi.GetAllTickersAsync);
    private const string GetOrderBook = nameof(IBitvavoRestClientSpotSharedApi.GetOrderBookAsync);
    private const string GetBookTicker = nameof(IBitvavoRestClientSpotSharedApi.GetBookTickerAsync);
    private const string GetRecentTrades = nameof(IBitvavoRestClientSpotSharedApi.GetRecentTradesAsync);

    private static readonly string[] _signedCapabilities =
    [
        GetBalances, GetFees, GetLedger,
        GetDepositAddresses, GetDepositHistory, GetWithdrawalHistory, Withdraw,
        CancelAllOrders, CancelAllSymbolOrders, EditOrder, EditOrderByClientOrderId,
        PlaceTriggerOrder, GetTriggerOrder, CancelTriggerOrder,
        PlaceOrder, GetOrder, GetOrderByClientOrderId, GetOpenOrders, GetClosedOrders, GetOrderTrades, GetUserTradeHistory, CancelOrder, CancelOrderByClientOrderId,
    ];

    private static readonly string[] _operatorCapabilities =
    [
        CancelAllOrders, CancelAllSymbolOrders, EditOrder, EditOrderByClientOrderId,
        PlaceOrder, CancelOrder, CancelOrderByClientOrderId,
        PlaceTriggerOrder, CancelTriggerOrder,
    ];

    private static readonly string[] _spotOnlyCapabilities =
    [
        GetSpotSymbols, GetTicker, GetAllTickers, GetOrderBook, GetBookTicker, GetRecentTrades,
        CancelAllSymbolOrders, EditOrder,
        PlaceTriggerOrder,
    ];

    private static readonly string[] _serverErrorCapabilities =
    [
        GetBalances, GetFees,
        GetDepositAddresses, GetDepositHistory, GetWithdrawalHistory,
        PlaceOrder, GetOrder, GetOrderByClientOrderId, GetOpenOrders, GetClosedOrders, GetOrderTrades, GetUserTradeHistory, CancelOrder, CancelOrderByClientOrderId,
    ];

    private static readonly IReadOnlyDictionary<string, CapabilityCall> _valid = CallsFor(EthEur, Operator());

    private static readonly IReadOnlyDictionary<string, CapabilityCall> _withoutOperator = CallsFor(EthEur, null);

    private static readonly IReadOnlyDictionary<string, CapabilityCall> _notSpot = CallsFor(new SharedSymbol(TradingMode.PerpetualLinear, "ETH", "EUR"), Operator());

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Every capability, called with a request for <paramref name="symbol"/> that carries <paramref name="parameters"/>.</summary>
    /// <param name="symbol">The symbol every request that names one is about.</param>
    /// <param name="parameters">The exchange parameters every request that takes some carries.</param>
    private static IReadOnlyDictionary<string, CapabilityCall> CallsFor(SharedSymbol symbol, ExchangeParameters? parameters)
        => new[]
        {
            CapabilityCall.Of(GetBalances, api => api.GetBalancesAsync(new GetBalancesRequest(), Ct)),
            CapabilityCall.Of(GetFees, api => api.GetFeesAsync(new GetFeeRequest(symbol), Ct)),
            CapabilityCall.Of(GetLedger, api => api.GetLedgerAsync(new GetLedgerRequest(), ct: Ct)),
            CapabilityCall.Of(GetDepositAddresses, api => api.GetDepositAddressesAsync(new GetDepositAddressesRequest("BTC"), Ct)),
            CapabilityCall.Of(GetDepositHistory, api => api.GetDepositHistoryAsync(new GetDepositsRequest(), ct: Ct)),
            CapabilityCall.Of(GetWithdrawalHistory, api => api.GetWithdrawalHistoryAsync(new GetWithdrawalsRequest(), ct: Ct)),
            CapabilityCall.Of(Withdraw, api => api.WithdrawAsync(new WithdrawRequest("BTC", 0.1m, "bc1qdest", network: "Bitcoin"), Ct)),
            CapabilityCall.Of(CancelAllOrders, api => api.CancelAllSpotOrdersAsync(new CancelAllOrdersRequest(parameters), Ct)),
            CapabilityCall.Of(CancelAllSymbolOrders, api => api.CancelAllSpotSymbolOrdersAsync(new CancelAllSymbolOrdersRequest(symbol, parameters), Ct)),
            CapabilityCall.Of(EditOrder, api => api.EditSpotOrderAsync(new EditOrderRequest(symbol, OrderId, SharedQuantity.Base(0.75m), 1600m, parameters), Ct)),
            CapabilityCall.Of(EditOrderByClientOrderId, api => api.EditSpotOrderByClientOrderIdAsync(new EditOrderRequest(symbol, ClientOrderId, null, 1600m, parameters), Ct)),
            CapabilityCall.Of(PlaceTriggerOrder, api => api.PlaceSpotTriggerOrderAsync(
                new PlaceSpotTriggerOrderRequest(symbol, SharedTriggerPriceDirection.PriceBelow, 1500m, SharedOrderSide.Sell, SharedQuantity.Base(0.5m), null, parameters), Ct)),
            CapabilityCall.Of(GetTriggerOrder, api => api.GetSpotTriggerOrderAsync(new GetOrderRequest(symbol, OrderId), Ct)),
            CapabilityCall.Of(CancelTriggerOrder, api => api.CancelSpotTriggerOrderAsync(new CancelOrderRequest(symbol, OrderId, parameters), Ct)),
            CapabilityCall.Of(PlaceOrder, api => api.PlaceSpotOrderAsync(
                new PlaceSpotOrderRequest(symbol, SharedOrderSide.Buy, SharedOrderType.Limit, SharedQuantity.Base(1m), 3000m, exchangeParameters: parameters), Ct)),
            CapabilityCall.Of(GetOrder, api => api.GetSpotOrderAsync(new GetOrderRequest(symbol, OrderId), Ct)),
            CapabilityCall.Of(GetOrderByClientOrderId, api => api.GetSpotOrderByClientOrderIdAsync(new GetOrderRequest(symbol, ClientOrderId), Ct)),
            CapabilityCall.Of(GetOpenOrders, api => api.GetOpenSpotOrdersAsync(new GetOpenOrdersRequest(), Ct)),
            CapabilityCall.Of(GetClosedOrders, api => api.GetClosedSpotOrdersAsync(new GetClosedOrdersRequest(symbol), ct: Ct)),
            CapabilityCall.Of(GetOrderTrades, api => api.GetSpotOrderTradesAsync(new GetOrderTradesRequest(symbol, OrderId), Ct)),
            CapabilityCall.Of(GetUserTradeHistory, api => api.GetSpotUserTradeHistoryAsync(new GetUserTradesRequest(symbol), ct: Ct)),
            CapabilityCall.Of(CancelOrder, api => api.CancelSpotOrderAsync(new CancelOrderRequest(symbol, OrderId, parameters), Ct)),
            CapabilityCall.Of(CancelOrderByClientOrderId, api => api.CancelSpotOrderByClientOrderIdAsync(new CancelOrderRequest(symbol, ClientOrderId, parameters), Ct)),
            CapabilityCall.Of(GetSpotSymbols, api => api.GetSpotSymbolsAsync(new GetSymbolsRequest(symbol.TradingMode), Ct)),
            CapabilityCall.Of(GetTicker, api => api.GetTickerAsync(new GetTickerRequest(symbol), Ct)),
            CapabilityCall.Of(GetAllTickers, api => api.GetAllTickersAsync(new GetTickersRequest(symbol.TradingMode), Ct)),
            CapabilityCall.Of(GetOrderBook, api => api.GetOrderBookAsync(new GetOrderBookRequest(symbol), Ct)),
            CapabilityCall.Of(GetBookTicker, api => api.GetBookTickerAsync(new GetBookTickerRequest(symbol), Ct)),
            CapabilityCall.Of(GetRecentTrades, api => api.GetRecentTradesAsync(new GetRecentTradesRequest(symbol), Ct)),
        }.ToDictionary(call => call.Name);

    /// <summary>The signed capabilities, as theory data.</summary>
    public static TheoryData<string> SignedCapabilities() => new(_signedCapabilities);

    /// <summary>The capabilities that change orders and so carry the operator, as theory data.</summary>
    public static TheoryData<string> OperatorCapabilities() => new(_operatorCapabilities);

    /// <summary>The capabilities that take a trading mode or a symbol and answer for spot only, as theory data.</summary>
    public static TheoryData<string> SpotOnlyCapabilities() => new(_spotOnlyCapabilities);

    /// <summary>The capabilities whose server error is the bad-signature answer, as theory data.</summary>
    public static TheoryData<string> ServerErrorCapabilities() => new(_serverErrorCapabilities);

    /// <summary>Calls one capability on a real client whose transport is <paramref name="handler"/>.</summary>
    /// <param name="handler">The transport every request is sent through.</param>
    /// <param name="calls">The capability matrix to call from.</param>
    /// <param name="capability">The capability to call.</param>
    /// <param name="withCredentials">Whether the client holds API credentials.</param>
    private static async Task<IHttpResult> CallAsync(StubHttpMessageHandler handler, IReadOnlyDictionary<string, CapabilityCall> calls, string capability, bool withCredentials = true)
        => await calls[capability].Call(handler.RestClient(withCredentials).SpotApi.SharedApi).ConfigureAwait(false);

    // ── the rules ────────────────────────────────────────────────────────────────────────

    [Theory]
    [MemberData(nameof(SignedCapabilities))]
    public async Task A_signed_capability_without_credentials_is_a_NoApiCredentialsError_and_sends_nothing(string capability)
    {
        var handler = new StubHttpMessageHandler("{}");

        var result = await CallAsync(handler, _valid, capability, withCredentials: false);

        result.Success.ShouldBeFalse();
        result.Error.ShouldBeOfType<NoApiCredentialsError>();
        handler.Requests.ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(OperatorCapabilities))]
    public async Task A_capability_that_changes_orders_without_an_OperatorId_is_an_ArgumentError_and_sends_nothing(string capability)
    {
        var handler = new StubHttpMessageHandler("{}");

        var result = await CallAsync(handler, _withoutOperator, capability);

        result.Success.ShouldBeFalse();
        var error = result.Error.ShouldBeOfType<ArgumentError>();
        error.ErrorType.ShouldBe(ErrorType.InvalidParameter);
        error.Message.ShouldNotBeNull().ShouldContain("OperatorId");
        handler.Requests.ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(SpotOnlyCapabilities))]
    public async Task A_symbol_that_is_not_spot_is_an_ArgumentError_and_sends_nothing(string capability)
    {
        var handler = new StubHttpMessageHandler("[]");

        var result = await CallAsync(handler, _notSpot, capability);

        result.Success.ShouldBeFalse();
        result.Error.ShouldBeOfType<ArgumentError>();
        handler.Requests.ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(ServerErrorCapabilities))]
    public async Task A_server_error_is_passed_through_unchanged(string capability)
    {
        var handler = StubHttpMessageHandler.BadSignature();

        var result = await CallAsync(handler, _valid, capability);

        result.Success.ShouldBeFalse();
        result.Error.ShouldBeTheBadSignatureError();
        handler.Requests.ShouldHaveSingleItem();
    }
}
