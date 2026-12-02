// Copyright (c) Bitvavo.Net contributors. Licensed under the MIT License.

using System.Text.Json;
using Bitvavo.Net.Clients.MessageHandlers;
using Bitvavo.Net.Objects.Internal;

namespace Bitvavo.Net.Tests;

/// <summary>Reads Bitvavo wire JSON into the response models with the options the REST handler deserializes with in production.</summary>
internal static class BitvavoWireJson
{
    private static readonly JsonSerializerOptions Options = new BitvavoRestSpotMessageHandler(BitvavoErrors.SpotMapping).Options;

    /// <summary>The model a wire payload deserializes to.</summary>
    /// <typeparam name="T">The model type.</typeparam>
    /// <param name="json">The JSON text as Bitvavo sends it.</param>
    public static T Read<T>(string json) => JsonSerializer.Deserialize<T>(json, Options)!;
}
