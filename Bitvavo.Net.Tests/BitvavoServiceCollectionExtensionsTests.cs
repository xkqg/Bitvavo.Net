// Copyright (c) Bitvavo.Net contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Bitvavo.Net.Extensions;
using Bitvavo.Net.Interfaces.Clients;
using Bitvavo.Net.Interfaces.Clients.SpotApi;
using Bitvavo.Net.Objects.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Options;
using Shouldly;
using Xunit;

namespace Bitvavo.Net.Tests;

/// <summary>
/// The DI registration as 0.4.0 consumers call it (<c>AddBitvavo()</c> and the REST/socket options delegates): the clients
/// resolve with the right lifetime and the typed HTTP client of the REST client carries a handler that is never rotated
/// underneath it. The library-options overloads are in <see cref="BitvavoLibraryOptionsRegistrationTests"/>, the Shared API client in <see cref="BitvavoSharedApiClientRegistrationTests"/>.
/// </summary>
public class BitvavoServiceCollectionExtensionsTests
{
    [Fact]
    public void The_rest_client_is_registered_per_resolution_and_the_socket_client_as_a_singleton()
    {
        var services = new ServiceCollection().AddBitvavo();

        services.Last(d => d.ServiceType == typeof(IBitvavoRestClient)).Lifetime.ShouldBe(ServiceLifetime.Transient);
        services.Last(d => d.ServiceType == typeof(IBitvavoSocketClient)).Lifetime.ShouldBe(ServiceLifetime.Singleton);
    }

    [Fact]
    public void Both_clients_and_their_spot_apis_resolve()
    {
        using var provider = new ServiceCollection().AddBitvavo().BuildServiceProvider();

        provider.GetRequiredService<IBitvavoRestClient>().SpotApi.ShouldNotBeNull();
        provider.GetRequiredService<IBitvavoSocketClient>().SpotApi.ShouldNotBeNull();
        provider.GetRequiredService<IBitvavoRestClientSpotApi>().ShouldNotBeNull();
        provider.GetRequiredService<IBitvavoSocketClientSpotApi>().ShouldNotBeNull();
    }

    [Fact]
    public void A_named_socket_options_delegate_binds_the_socket_options()
    {
        var services = new ServiceCollection();

        services.AddBitvavo(restOptionsDelegate: o => o.ReceiveWindowMs = 4_000, socketOptionsDelegate: o => o.ReceiveWindowMs = 5_000);

        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IOptions<BitvavoSocketOptions>>().Value.ReceiveWindowMs.ShouldBe(5_000);
    }

    [Fact]
    public void The_rest_http_handler_is_never_rotated_underneath_the_client()
    {
        using var provider = new ServiceCollection().AddBitvavo().BuildServiceProvider();

        var options = provider.GetRequiredService<IOptionsMonitor<HttpClientFactoryOptions>>().Get(typeof(IBitvavoRestClient).Name);

        options.HandlerLifetime.ShouldBe(Timeout.InfiniteTimeSpan);
    }
}
