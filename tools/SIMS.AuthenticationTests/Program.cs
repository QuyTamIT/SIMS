namespace SIMS.AuthenticationTests;

internal static class Program
{
    internal static async Task<int> Main(string[] args)
    {
        // Test hosts do not need file-change notifications; avoid native watcher races on Windows.
        Environment.SetEnvironmentVariable("DOTNET_USE_POLLING_FILE_WATCHER", "1");
        if (args.SequenceEqual(new[] { "--ui-snapshots" })) return await UiSnapshots.Capture();
        if (args.SequenceEqual(new[] { "--premium-snapshots" })) return await UiSnapshots.Capture(premium: true);
        if (args.SequenceEqual(new[] { "--theme-snapshots" })) return await ThemeSnapshots.Capture();
        if (args.SequenceEqual(new[] { "--login-snapshots" })) return await LoginSnapshots.Capture();
        if (args.SequenceEqual(new[] { "--courses-ui-preview" })) return await CoursesUiPreview.Run();
        if (args.Length == 0 || args.SequenceEqual(new[] { "--offline" })) return await AuthenticationSuite.Run();
        if (args.SequenceEqual(new[] { "--live" })) return await LiveAuthenticationTests.Run();
        if (args.SequenceEqual(new[] { "--database-read" })) return await DashboardDatabaseRead.Run();
        if (args.SequenceEqual(new[] { "--student-offline" })) return await StudentManagementSuite.Run();
        if (args.SequenceEqual(new[] { "--ui-foundation-offline" })) return await UiFoundationSuite.Run();
        if (args.SequenceEqual(new[] { "--public-ui-offline" })) return await PublicUiSuite.Run();
        if (args.SequenceEqual(new[] { "--request-workflow-offline" })) return await AccountRequestWorkflowSuite.Run();
        if (args.SequenceEqual(new[] { "--password-recovery-offline" })) return await PasswordRecoverySuite.Run();
        if (args.SequenceEqual(new[] { "--email-notification-offline" })) return await EmailNotificationSuite.Run();
        if (args.SequenceEqual(new[] { "--faculty-offline" })) return await FacultyManagementSuite.Run();
        if (args.SequenceEqual(new[] { "--academic-offline" })) return await AcademicManagementSuite.Run();
        if (args.SequenceEqual(new[] { "--phase8-offline" })) return await Phase8Suite.Run();
        if (args.SequenceEqual(new[] { "--semester-naming-offline" })) return await SemesterNamingSuite.Run();
        if (args.SequenceEqual(new[] { "--phase8-database-read" })) return await Phase8DatabaseRead.Run();
        if (args.SequenceEqual(new[] { "--academic-database-read" })) return await AcademicDatabaseRead.Run();
        if (args.SequenceEqual(new[] { "--academic-assignment" })) { await TeachingAssignmentSuite.Run(); return await AuthenticationSuite.Complete("academic-assignment"); }
        if (args.SequenceEqual(new[] { "--academic-portal" })) { await AcademicPortalSuite.Run(); return await AuthenticationSuite.Complete("academic-portal"); }
        if (args.SequenceEqual(new[] { "--academic-concurrency" })) { await AcademicConcurrencySuite.Run(); return await AuthenticationSuite.Complete("academic-concurrency"); }
        if (args.SequenceEqual(new[] { "--faculty-grade-audit-offline" })) { await FacultyGradeAuditSuite.Run(); return await AuthenticationSuite.Complete("faculty-grade-audit-offline"); }
        if (args.SequenceEqual(new[] { "--faculty-database-read" })) return await FacultyDatabaseRead.Run();
        if (args.SequenceEqual(new[] { "--student-database-read" })) return await StudentDatabaseRead.Run();
        if (args.FirstOrDefault() == "--student-sql-write") return await StudentSqlWriteTests.Run(args);
        Console.WriteLine("Usage: --offline, --database-read, --live, --student-offline, --student-database-read, --student-sql-write, --ui-foundation-offline, --faculty-offline, --faculty-database-read, --academic-offline, --academic-database-read, --academic-assignment, --academic-portal, --academic-concurrency. Secrets must come from environment variables.");
        return 2;
    }
}
