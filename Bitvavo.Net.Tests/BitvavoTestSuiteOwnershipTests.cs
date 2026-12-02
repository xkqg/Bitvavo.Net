// Copyright (c) Bitvavo.Net contributors. Licensed under the MIT License.

using System.Text.RegularExpressions;
using Shouldly;
using Xunit;

namespace Bitvavo.Net.Tests;

/// <summary>
/// Keeps every piece of test infrastructure and every asserted fact with one owner, so the suite does not grow copies again:
/// each rule names a source pattern, the files allowed to contain it and how often it may occur in the whole test project.
/// The wire shape of a native REST endpoint (verb, path and query, body, signature) is owned by <c>BitvavoEndpointContracts</c> and
/// <c>BitvavoWireGoldenTests</c>; the per-client REST tests assert what the client reads (response mapping, errors).
/// </summary>
public class BitvavoTestSuiteOwnershipTests
{
    /// <summary>One ownership rule.</summary>
    /// <param name="Pattern">The source pattern the rule is about.</param>
    /// <param name="AllowedIn">Where the pattern may occur, as a test on the file name; null means anywhere.</param>
    /// <param name="MaxOccurrences">How often the pattern may occur over the whole test project.</param>
    public sealed record Rule(Regex Pattern, Func<string, bool>? AllowedIn, int MaxOccurrences = int.MaxValue);

    /// <summary>The per-client REST test files: they assert what the client reads, never the wire shape.</summary>
    private static readonly string[] PerClientRestTests =
    [
        "BitvavoRestClientSpotApiAccountTests.cs",
        "BitvavoRestClientSpotApiFundingTests.cs",
        "BitvavoRestClientSpotApiInstitutionalTests.cs",
        "BitvavoRestClientSpotApiReportTests.cs",
        "BitvavoRestClientSpotApiTradingTests.cs",
        "BitvavoRestClientSpotApiExchangeDataTests.cs",
    ];

    /// <summary>The rules, by name.</summary>
    public static readonly IReadOnlyDictionary<string, Rule> Rules = new Dictionary<string, Rule>
    {
        ["the REST test client is built by StubHttpMessageHandlerExtensions"] =
            new(new Regex(@"new HttpClient\("), file => file == "StubHttpMessageHandlerExtensions.cs"),
        ["the recording socket test client is built by RecordingSocketFactory"] =
            new(new Regex(@"ConfigureSocketClient\(|new BitvavoSocketClient\(\s*(new LoggerFactory|loggerFactory)"), file => file == "RecordingSocketFactory.cs"),
        ["the expected HMAC is computed by BitvavoTestCredentials"] =
            new(new Regex(@"new HMACSHA256\("), file => file == "BitvavoTestCredentials.cs", MaxOccurrences: 1),
        ["the shared ETH-EUR symbol and the exchange parameters live in BitvavoSharedTestData"] =
            new(new Regex(@"SharedSymbol EthEur\s*(=>|=)|ExchangeParameters Operator\("), file => file == "BitvavoSharedTestData.cs"),
        ["request assertions are HttpRequestMessage extensions"] =
            new(new Regex(@"void ShouldBeSigned\(|Task<string> BodyOf(Async)?\("), file => file == "HttpRequestMessageAssertions.cs"),
        ["canned responses are built by StubHttpMessageHandler"] =
            new(new Regex(@"HttpResponseMessage Json\(|StubHttpMessageHandler BadSignature\("), file => file == "StubHttpMessageHandler.cs"),
        ["process-wide default options are swapped by ProcessWideDefaults"] =
            new(new Regex(@"Bitvavo(Rest|Socket)Options\.Default\s*=[^=]"), file => file == "ProcessWideDefaults.cs"),
        ["an in-memory configuration is built in one place"] =
            new(new Regex(@"new ConfigurationBuilder\(\)"), null, MaxOccurrences: 1),
        ["the socket subscription validator is built in one place"] =
            new(new Regex(@"new SocketSubscriptionValidator<"), null, MaxOccurrences: 1),
        ["the per-client REST tests do not assert the wire shape"] =
            new(new Regex(@"RequestUri|\.Method\b|Bitvavo-Access-Signature|ShouldBeSigned"), file => !PerClientRestTests.Contains(file)),
    };

    /// <summary>The rule names, as theory data.</summary>
    public static TheoryData<string> RuleNames() => new(Rules.Keys);

    [Theory]
    [MemberData(nameof(RuleNames))]
    public void Every_rule_holds_over_the_test_sources(string name)
    {
        var rule = Rules[name];
        var hits = TestSources()
            .SelectMany(file => File.ReadLines(file).Select((line, index) => (File: file, Line: index + 1, Text: line)))
            .Where(line => rule.Pattern.IsMatch(line.Text) && !Path.GetFileName(line.File).Equals("BitvavoTestSuiteOwnershipTests.cs", StringComparison.Ordinal))
            .ToList();

        var misplaced = hits
            .Where(hit => rule.AllowedIn is { } allowed && !allowed(Path.GetFileName(hit.File)))
            .Select(hit => $"{Path.GetFileName(hit.File)}:{hit.Line}")
            .ToList();

        misplaced.ShouldBeEmpty($"{name}; misplaced: {string.Join(", ", misplaced)}");
        hits.Count.ShouldBeLessThanOrEqualTo(rule.MaxOccurrences, $"{name}; at: {string.Join(", ", hits.Select(hit => $"{Path.GetFileName(hit.File)}:{hit.Line}"))}");
    }

    /// <summary>Every C# source file of the test project, found from the build output by walking up to the solution.</summary>
    private static IEnumerable<string> TestSources()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Bitvavo.Net.slnx")))
        {
            directory = directory.Parent;
        }

        directory.ShouldNotBeNull("the solution folder above the test output");
        var root = Path.Combine(directory.FullName, "Bitvavo.Net.Tests");
        return Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));
    }
}
