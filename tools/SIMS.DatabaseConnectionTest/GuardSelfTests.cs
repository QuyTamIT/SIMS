using System.Data;
using Microsoft.Data.SqlClient;

namespace SIMS.DatabaseConnectionTest;

internal static class GuardSelfTests
{
    internal static bool Run()
    {
        var cases = new (string Sql, bool Allowed)[]
        {
            ("SELECT 1", true),
            (" SELECT COUNT_BIG(*) FROM [Students]", true),
            ("SELECT [UpdatedAt] FROM [Students]", true),
            ("INSERT INTO [Students] DEFAULT VALUES", false),
            ("UPDATE [Students] SET [IsDeleted] = 1", false),
            ("DELETE FROM [Students]", false),
            ("DROP TABLE [Students]", false),
            ("ALTER TABLE [Students] ADD [Probe] int", false),
            ("TRUNCATE TABLE [Students]", false),
            ("SELECT * INTO [Probe] FROM [Students]", false),
            ("SELECT 1; DELETE FROM [Students]", false),
            ("SELECTED", false)
        };

        var failures = 0;
        foreach (var (sql, expected) in cases)
        {
            using var command = new SqlCommand(sql);
            var allowed = true;
            try { new ReadOnlyCommandGuard().ValidateRead(command); }
            catch (InvalidOperationException) { allowed = false; }
            if (allowed != expected)
                failures++;
        }

        using var procedure = new SqlCommand("ReadProcedure") { CommandType = CommandType.StoredProcedure };
        try { new ReadOnlyCommandGuard().ValidateRead(procedure); failures++; }
        catch (InvalidOperationException) { }

        Console.WriteLine($"Read-only guard self-tests: {cases.Length + 1 - failures}/{cases.Length + 1} passed; no database used.");
        return failures == 0;
    }
}
