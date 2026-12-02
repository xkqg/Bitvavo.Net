// Copyright (c) Bitvavo.Net contributors. Licensed under the MIT License.

using System;
using System.Collections.Frozen;
using System.Collections.Generic;

namespace Bitvavo.Net.Objects.Internal;

/// <summary>
/// Maps the strings Bitvavo sends for a field to values, matched without regard to case; a string it does not list, and a missing
/// one, map to the one fallback value. Bitvavo adds values over time, so an unknown string is never an error.
/// </summary>
/// <typeparam name="T">The value a wire string maps to.</typeparam>
internal sealed class WireStringMap<T>
{
    private readonly FrozenDictionary<string, T> _entries;
    private readonly T _unknown;

    /// <summary>A map over <paramref name="entries"/> that answers <paramref name="unknown"/> for anything else.</summary>
    /// <param name="entries">The known wire strings and their values.</param>
    /// <param name="unknown">The value of a string that is missing or not listed.</param>
    public WireStringMap(IEnumerable<KeyValuePair<string, T>> entries, T unknown)
    {
        _entries = entries.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
        _unknown = unknown;
    }

    /// <summary>The value of <paramref name="wire"/>, or the fallback when it is null or not listed.</summary>
    /// <param name="wire">The string as Bitvavo sent it.</param>
    public T this[string? wire] => wire is not null && _entries.TryGetValue(wire, out var value) ? value : _unknown;
}
