// Copyright (c) Bitvavo.Net contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Bitvavo.Net.Clients;
using Bitvavo.Net.Enums;
using Shouldly;
using Xunit;

namespace Bitvavo.Net.Tests;

/// <summary>
/// Subscriptions that overlap, against a model of Bitvavo's server: per connection it holds the replay of the frames sent on it
/// and sends an event only on a connection that holds the event's entry. Pinned invariant: an entry stays subscribed server-side
/// until the last live subscription that needs it closes, whichever connections CryptoExchange.Net puts the subscriptions on.
/// Re-run on every CryptoExchange.Net bump (history and measurements: ARCHITECTURE section 5).
/// </summary>
public class BitvavoOverlappingSubscriptionTests
{
    private const string EthTrade = """{"event":"trade","timestamp":1548685870299,"market":"ETH-EUR","id":"a1","amount":"1","price":"3000","side":"buy"}""";

    private const string EthCandleHour = """{"event":"candle","market":"ETH-EUR","interval":"1h","candle":[[1714132800000,"2003.35","2004.46","2001.95","2004.20","28.85"]]}""";

    /// <summary>A socket client on a recording transport, plus the server model over all its connections.</summary>
    /// <param name="withCredentials">True to give the client stub API credentials, which private subscriptions need.</param>
    private sealed class Rig(bool withCredentials = false)
    {
        private readonly RecordingSocketFactory.Rig _rig = RecordingSocketFactory.Create(withCredentials ? "test-key" : null);

        /// <summary>The client under test.</summary>
        public BitvavoSocketClient Client => _rig.Client;

        /// <summary>True when the server holds nothing for the client any more (unsubscribed, or every connection closed).</summary>
        public bool FeedEnded => ServerSide().Count == 0;

        /// <summary>The entries the server holds over all open connections of the client, as <c>name:market:interval</c>.</summary>
        public SortedSet<string> ServerSide() => new(_rig.Factory.Connections.SelectMany(connection => connection.ServerSide()), StringComparer.Ordinal);

        /// <summary>Publishes an event the way the server does: on every connection that holds its entry, on no other.</summary>
        /// <param name="entry">The entry the event belongs to, as <c>name:market:interval</c> (for example <c>trades:ETH-EUR:</c>).</param>
        /// <param name="message">The raw event frame.</param>
        public void Publish(string entry, string message)
        {
            foreach (var connection in _rig.Factory.Connections)
            {
                connection.Deliver(entry, message);
            }
        }
    }

    /// <summary>Two identical subscriptions both get every event; closing one leaves the feed running, closing the last ends it.</summary>
    [Fact]
    public async Task Two_identical_trade_subscriptions_share_the_feed_until_the_last_one_closes()
    {
        var rig = new Rig();
        var a = 0;
        var b = 0;
        var subA = await rig.Client.SpotApi.ExchangeData.SubscribeToTradeUpdatesAsync("ETH-EUR", _ => a++, TestContext.Current.CancellationToken);
        var subB = await rig.Client.SpotApi.ExchangeData.SubscribeToTradeUpdatesAsync("ETH-EUR", _ => b++, TestContext.Current.CancellationToken);
        subA.Success.ShouldBeTrue();
        subB.Success.ShouldBeTrue();

        rig.Publish("trades:ETH-EUR:", EthTrade);
        a.ShouldBe(1);
        b.ShouldBe(1);

        await subA.Data.CloseAsync();
        rig.ServerSide().ShouldContain("trades:ETH-EUR:", "B is still subscribed");
        rig.Publish("trades:ETH-EUR:", EthTrade);
        b.ShouldBe(2);

        await subB.Data.CloseAsync();
        rig.FeedEnded.ShouldBeTrue("the last subscription closed: unsubscribe frame or closed connection");
    }

    /// <summary>
    /// The superset came first and covered the subset, whose subscribe frame was therefore never sent. Closing the superset must
    /// unsubscribe only the market nobody else needs.
    /// </summary>
    [Fact]
    public async Task A_subset_subscription_keeps_its_feed_when_the_superset_that_covered_it_closes()
    {
        var rig = new Rig();
        var b = 0;
        var subA = await rig.Client.SpotApi.ExchangeData.SubscribeToTradeUpdatesAsync(["BTC-EUR", "ETH-EUR"], _ => { }, TestContext.Current.CancellationToken);
        var subB = await rig.Client.SpotApi.ExchangeData.SubscribeToTradeUpdatesAsync("ETH-EUR", _ => b++, TestContext.Current.CancellationToken);
        subA.Success.ShouldBeTrue();
        subB.Success.ShouldBeTrue();

        await subA.Data.CloseAsync();

        rig.ServerSide().ShouldContain("trades:ETH-EUR:", "B (ETH-EUR) is still subscribed, so the server must still send it");
        rig.ServerSide().ShouldNotContain("trades:BTC-EUR:", "nobody needs BTC-EUR any more");
        rig.Publish("trades:ETH-EUR:", EthTrade);
        b.ShouldBe(1);
    }

    /// <summary>The reverse order: the subset first, then the superset. Closing the subset must not take the superset's market down.</summary>
    [Fact]
    public async Task A_superset_subscription_keeps_its_feed_when_the_subset_that_came_first_closes()
    {
        var rig = new Rig();
        var a = 0;
        var subB = await rig.Client.SpotApi.ExchangeData.SubscribeToTradeUpdatesAsync("ETH-EUR", _ => { }, TestContext.Current.CancellationToken);
        var subA = await rig.Client.SpotApi.ExchangeData.SubscribeToTradeUpdatesAsync(["BTC-EUR", "ETH-EUR"], _ => a++, TestContext.Current.CancellationToken);
        subA.Success.ShouldBeTrue();
        subB.Success.ShouldBeTrue();

        await subB.Data.CloseAsync();

        rig.ServerSide().ShouldContain("trades:ETH-EUR:");
        rig.ServerSide().ShouldContain("trades:BTC-EUR:");
        rig.Publish("trades:ETH-EUR:", EthTrade);
        a.ShouldBe(1);
    }

    /// <summary>The order and fill subscriptions are two subscriptions on ONE Bitvavo channel (<c>account</c>): closing the fill subscription must not stop the order events.</summary>
    [Fact]
    public async Task Closing_the_fill_subscription_keeps_the_order_events_of_the_shared_account_channel()
    {
        var rig = new Rig(withCredentials: true);
        var orders = 0;
        var orderSub = await rig.Client.SpotApi.Account.SubscribeToOrderUpdatesAsync(["BTC-EUR"], _ => orders++, TestContext.Current.CancellationToken);
        var fillSub = await rig.Client.SpotApi.Account.SubscribeToFillUpdatesAsync(["BTC-EUR"], _ => { }, TestContext.Current.CancellationToken);
        orderSub.Success.ShouldBeTrue();
        fillSub.Success.ShouldBeTrue();

        await fillSub.Data.CloseAsync();

        rig.ServerSide().ShouldContain("account:BTC-EUR:", "the order subscription still needs the account channel");
        rig.Publish("account:BTC-EUR:", BitvavoSocketAccountDispatchTests.OrderEvent);
        orders.ShouldBe(1);
    }

    /// <summary>The other way round: closing the order subscription keeps the fill events.</summary>
    [Fact]
    public async Task Closing_the_order_subscription_keeps_the_fill_events_of_the_shared_account_channel()
    {
        var rig = new Rig(withCredentials: true);
        var orderSub = await rig.Client.SpotApi.Account.SubscribeToOrderUpdatesAsync(["BTC-EUR"], _ => { }, TestContext.Current.CancellationToken);
        var fillSub = await rig.Client.SpotApi.Account.SubscribeToFillUpdatesAsync(["BTC-EUR"], _ => { }, TestContext.Current.CancellationToken);
        orderSub.Success.ShouldBeTrue();
        fillSub.Success.ShouldBeTrue();

        await orderSub.Data.CloseAsync();

        rig.ServerSide().ShouldContain("account:BTC-EUR:", "the fill subscription still needs the account channel");
    }

    /// <summary>Two candle subscriptions of one market with different intervals are different channels: closing one ends only its interval.</summary>
    [Fact]
    public async Task Closing_one_candle_interval_keeps_the_other_interval_of_the_same_market()
    {
        var rig = new Rig();
        var hours = 0;
        var subHour = await rig.Client.SpotApi.ExchangeData.SubscribeToKlineUpdatesAsync("ETH-EUR", KlineInterval.OneHour, _ => hours++, TestContext.Current.CancellationToken);
        var subDay = await rig.Client.SpotApi.ExchangeData.SubscribeToKlineUpdatesAsync("ETH-EUR", KlineInterval.OneDay, _ => { }, TestContext.Current.CancellationToken);
        subHour.Success.ShouldBeTrue();
        subDay.Success.ShouldBeTrue();

        await subDay.Data.CloseAsync();

        rig.ServerSide().ShouldContain("candles:ETH-EUR:1h");
        rig.ServerSide().ShouldNotContain("candles:ETH-EUR:1d");
        rig.Publish("candles:ETH-EUR:1h", EthCandleHour);
        hours.ShouldBe(1);
    }
}
