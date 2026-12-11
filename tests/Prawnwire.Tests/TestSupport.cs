using System.Collections.Concurrent;
using System.Text.Json;
using Xunit.Abstractions;
using Xunit.Sdk;

[assembly: CollectionBehavior(MaxParallelThreads = 3)]

namespace Prawnwire.Tests;

/// <summary>The shared conformance file, copied from the contract.</summary>
internal static class CasesFile
{
    private static readonly JsonElement Root =
        JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "cases.json"))).RootElement;

    public static JsonElement Constants => Root.GetProperty("constants");

    public static IReadOnlyList<JsonElement> Cases { get; } = Root.GetProperty("cases").EnumerateArray().ToArray();

    public static IReadOnlyList<JsonElement> Webhooks { get; } =
        Root.GetProperty("webhookSignatureCases").EnumerateArray().ToArray();

    public static TheoryData<string> Ids(IReadOnlyList<JsonElement> entries)
    {
        var data = new TheoryData<string>();
        foreach (var entry in entries)
        {
            data.Add(entry.GetProperty("id").GetString()!);
        }

        return data;
    }
}

/// <summary>The ids that ran, so a case that silently does not run fails the suite.</summary>
public sealed class ExecutionLog
{
    private readonly ConcurrentDictionary<string, bool> _ids = new();

    public void Ran(string id) => Assert.True(_ids.TryAdd(id, true), $"{id} appears twice");

    public int Count => _ids.Count;
}

/// <summary>Runs the methods whose names start with <c>Zz</c> after everything else in their class.</summary>
public sealed class GuardLast : ITestCaseOrderer
{
    public IEnumerable<TTestCase> OrderTestCases<TTestCase>(IEnumerable<TTestCase> testCases)
        where TTestCase : ITestCase =>
        testCases
            .OrderBy(test => test.TestMethod.Method.Name.StartsWith("Zz", StringComparison.Ordinal))
            .ThenBy(test => test.DisplayName, StringComparer.Ordinal);
}
