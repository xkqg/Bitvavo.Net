// Copyright (c) Bitvavo.Net contributors. Licensed under the MIT License.

using Bitvavo.Net.Clients.SpotApi;
using Bitvavo.Net.Objects.Internal;
using CryptoExchange.Net.SharedApis;

namespace Bitvavo.Net.Tests;

/// <summary>Shared-API test values used by more than one test class.</summary>
internal static class BitvavoSharedTestData
{
    /// <summary>The spot ETH/EUR symbol.</summary>
    public static SharedSymbol EthEur => new(TradingMode.Spot, "ETH", "EUR");

    /// <summary>The Bitvavo exchange parameters that carry an operator id.</summary>
    /// <param name="id">The operator id.</param>
    public static ExchangeParameters Operator(long id = 7)
        => new(new ExchangeParameter(BitvavoExchange.ExchangeName, BitvavoSharedParameters.OperatorId, id));
}
