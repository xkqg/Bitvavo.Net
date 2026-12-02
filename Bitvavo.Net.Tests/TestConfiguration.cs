// Copyright (c) Bitvavo.Net contributors. Licensed under the MIT License.

using Microsoft.Extensions.Configuration;

namespace Bitvavo.Net.Tests;

/// <summary>Builds the in-memory configuration the options-binding tests read from.</summary>
internal static class TestConfiguration
{
    /// <summary>A configuration holding exactly the given key/value pairs.</summary>
    /// <param name="values">The configuration entries, keyed by their colon-separated path.</param>
    public static IConfiguration From(IEnumerable<KeyValuePair<string, string?>> values)
        => new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}
