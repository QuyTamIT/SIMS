namespace SIMS.AuthenticationTests;

/// <summary>Exposes the existing offline regression cases to external test runners.</summary>
public static class Phase8TestCases
{
    private static readonly Lazy<IReadOnlyDictionary<string, AuthenticationSuite.OfflineCheck>> Cases =
        new(() => AuthenticationSuite.CollectPhase8ChecksAsync().GetAwaiter().GetResult()
            .ToDictionary(check => check.Name, StringComparer.Ordinal));

    public static IEnumerable<string> Names => Cases.Value.Keys;

    public static Task RunAsync(string name) =>
        Cases.Value.TryGetValue(name, out var check)
            ? AuthenticationSuite.RunOfflineCheckAsync(check)
            : throw new ArgumentException("Unknown Phase 8 test case.", nameof(name));
}
