using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SIMS.Application.Students;
using SIMS.Domain.Entities;
using SIMS.Persistence;
using SIMS.Persistence.Students;
using SIMS.Persistence.Faculties;

namespace SIMS.AuthenticationTests;

internal static class StudentSqlWriteTests
{
    internal static async Task<int> Run(string[] args)
    {
        // No fallback to appsettings/DefaultConnection. No flags means SKIP before any connection.
        if (args.Length == 1)
            return await Report(new { Status = "SKIP", Reason = "NoConfirmedTestTarget", Connected = false, Attempted = false }, 3);
        if (args.Length != 5 || args[1] != "--confirmed-server" || args[3] != "--confirmed-database") return 2;
        try
        {
            var connection = StudentWriteTestTarget.Validate(Environment.GetEnvironmentVariable("SIMS_STUDENT_TEST_CONNECTION"), args[2], args[4]);
            var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection.ConnectionString).Options;
            await using var db = new ApplicationDbContext(options);
            var target = await db.Database.SqlQueryRaw<StudentSqlTarget>(
                "SELECT CONVERT(nvarchar(128), SERVERPROPERTY('ServerName')) AS [Server], CONVERT(nvarchar(128), DB_NAME()) AS [Database]").SingleAsync();
            if (!target.Server.Equals(args[2], StringComparison.OrdinalIgnoreCase) || !target.Database.Equals(args[4], StringComparison.OrdinalIgnoreCase) ||
                target.Database.Equals("SIMSDb", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("ObservedTargetMismatch");
            // Existing compatible schema only. All fixtures belong to this transaction and are rolled back.
            await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var department = new Department { Id = Guid.NewGuid(), Code = "SYNTHETIC-7A", Name = "Synthetic test department", Description = "Test owned", CreatedAt = DateTime.UtcNow };
            var semester = new Semester { Id = Guid.NewGuid(), Name = "Synthetic test term", StartDate = new DateTime(2025, 1, 1), EndDate = new DateTime(2025, 6, 1), CreatedAt = DateTime.UtcNow };
            var course = new Course { Id = Guid.NewGuid(), Code = "SYNTHETIC-7A", Title = "Synthetic test course", Description = "Test owned", DepartmentId = department.Id, CreatedAt = DateTime.UtcNow };
            db.AddRange(department, semester, course); await db.SaveChangesAsync(); db.ChangeTracker.Clear();
            var service = new StudentManagementService(new StudentStore(db, new FacultyTransactionFactory(db)));
            var data = new StudentWriteData(new DateTime(2001, 2, 3), "Synthetic address", new DateTime(2020, 9, 1), department.Id, null);
            var code = "SYNTHETIC-" + Guid.NewGuid().ToString("N");
            var created = await service.CreateAsync(new(code, data));
            Require(created.Outcome == StudentOutcome.Saved); var id = created.Id!.Value;
            db.Enrollments.Add(new Enrollment { Id = Guid.NewGuid(), StudentId = id, CourseId = course.Id, SemesterId = semester.Id, Grade = 7.25, CreatedAt = DateTime.UtcNow });
            db.AcademicRecords.Add(new AcademicRecord { Id = Guid.NewGuid(), StudentId = id, SemesterId = semester.Id, GPA = 2.75, CPA = 3.1, AcademicStatus = "Synthetic", CreatedAt = DateTime.UtcNow });
            await db.SaveChangesAsync(); db.ChangeTracker.Clear();
            var snapshot = StudentMutationSuite.AcademicSnapshot(db, id);
            Require((await service.CreateAsync(new(code, data))).Outcome == StudentOutcome.Invalid);
            Require((await service.EditAsync(id, new(data with { Address = "Updated synthetic" }, null))).Outcome == StudentOutcome.Saved);
            db.ChangeTracker.Clear();
            Require((await service.EditAsync(id, new(data, null))).Outcome == StudentOutcome.Conflict);
            var row = (await service.GetDetailsAsync(id))!.Profile;
            Require((await service.SetDeletedAsync(id, true, row.UpdatedAt)).Outcome == StudentOutcome.Saved); db.ChangeTracker.Clear();
            row = (await service.GetDetailsAsync(id))!.Profile;
            Require(row.IsDeleted && (await service.SetDeletedAsync(id, false, row.UpdatedAt)).Outcome == StudentOutcome.Saved);
            Require(StudentMutationSuite.AcademicSnapshot(db, id) == snapshot);
            await transaction.RollbackAsync();
            return await Report(new
            {
                Status = "PASS",
                TargetVerified = true,
                SyntheticOnly = true,
                RolledBack = true,
                Checks = new[] { "Create round-trip", "Duplicate", "Edit", "Stale version", "Soft delete", "Restore", "Academic preservation" },
                ConcurrentTwoConnections = "NOT VERIFIED",
                AuthenticationTested = false
            }, 0);
        }
        catch (Exception error)
        {
            return await Report(new { Status = "FAIL", FailureType = error.GetType().Name }, 1);
        }
    }
    private static void Require(bool condition) { if (!condition) throw new InvalidOperationException("SyntheticStudentAssertion"); }
    private static async Task<int> Report(object result, int exitCode)
    {
        var json = JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        Directory.CreateDirectory("tools/SIMS.AuthenticationTests/obj");
        await File.WriteAllTextAsync("tools/SIMS.AuthenticationTests/obj/latest-student-sql-write-result.json", json);
        Console.WriteLine(json); return exitCode;
    }
}
public sealed class StudentSqlTarget
{
    public string Server { get; set; } = "";
    public string Database { get; set; } = "";
}
