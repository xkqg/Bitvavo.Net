// Copyright (c) Bitvavo.Net contributors. Licensed under the MIT License.

using Bitvavo.Net.Objects.Options;

namespace Bitvavo.Net.Tests;

/// <summary>
/// Scopes a change of the process-wide default options: it captures <see cref="BitvavoRestOptions.Default"/> and
/// <see cref="BitvavoSocketOptions.Default"/> on creation, so the test may replace them (for example through
/// <c>SetDefaultOptions</c>), and puts both back on dispose.
/// </summary>
internal sealed class ProcessWideDefaults : IDisposable
{
    private readonly BitvavoRestOptions _rest = BitvavoRestOptions.Default;
    private readonly BitvavoSocketOptions _socket = BitvavoSocketOptions.Default;

    /// <summary>Restores the REST and socket defaults captured on creation.</summary>
    public void Dispose()
    {
        BitvavoRestOptions.Default = _rest;
        BitvavoSocketOptions.Default = _socket;
    }
}
