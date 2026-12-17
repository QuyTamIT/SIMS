using SIMS.AuthenticationTests;
using Xunit;

namespace SIMS.Web.Tests;

public sealed class Phase8OfflineTests
{
    public static IEnumerable<object[]> Cases =>
        Phase8TestCases.Names.Select(name => new object[] { name });

    [Theory]
    [MemberData(nameof(Cases))]
    public Task Run_existing_offline_case(string name) => Phase8TestCases.RunAsync(name);
}
