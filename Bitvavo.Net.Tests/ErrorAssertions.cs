// Copyright (c) Bitvavo.Net contributors. Licensed under the MIT License.

using CryptoExchange.Net.Objects;
using CryptoExchange.Net.Objects.Errors;
using Shouldly;

namespace Bitvavo.Net.Tests;

/// <summary>Assertions on the errors the client returns.</summary>
internal static class ErrorAssertions
{
    /// <summary>Asserts the error is Bitvavo's bad-signature answer: an unauthorized server error with code 309.</summary>
    /// <param name="error">The error of a failed result.</param>
    public static void ShouldBeTheBadSignatureError(this Error? error)
    {
        var serverError = error.ShouldBeOfType<ServerError>();
        serverError.ErrorType.ShouldBe(ErrorType.Unauthorized);
        serverError.Code.ShouldBe(309);
    }
}
