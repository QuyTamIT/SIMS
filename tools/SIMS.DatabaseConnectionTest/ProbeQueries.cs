using Microsoft.EntityFrameworkCore;
using SIMS.Persistence;

namespace SIMS.DatabaseConnectionTest;

internal static class ProbeQueries
{
    internal const int SampleLimit = 100;

    internal static async Task ReadTables(ApplicationDbContext db, ProbeReport report)
    {
        await Read("Students", db.Students.AsNoTracking().OrderBy(row => row.Id), report);
        await Read("Faculties", db.Faculties.AsNoTracking().OrderBy(row => row.Id), report);
        await Read("Departments", db.Departments.AsNoTracking().OrderBy(row => row.Id), report);
        await Read("Courses", db.Courses.AsNoTracking().OrderBy(row => row.Id), report);
        await Read("Semesters", db.Semesters.AsNoTracking().OrderBy(row => row.Id), report);
        await Read("Enrollments", db.Enrollments.AsNoTracking().OrderBy(row => row.Id), report);
        await Read("AcademicRecords", db.AcademicRecords.AsNoTracking().OrderBy(row => row.Id), report);
        // Do not fetch Identity hashes, stamps, names, email or phone.
        await Read("AspNetUsers", db.Users.AsNoTracking().OrderBy(row => row.Id)
            .Select(row => new { row.Id, row.IsActive, row.CreatedAt }), report);
        await Read("AspNetRoles", db.Roles.AsNoTracking().OrderBy(row => row.Id)
            .Select(row => new { row.Id }), report);
    }

    private static async Task Read<T>(string name, IQueryable<T> query, ProbeReport report)
    {
        var result = report.Tables.Single(table => table.Table == name);
        try
        {
            result.TotalRows = await query.LongCountAsync();
            var rows = await query.Take(SampleLimit).ToListAsync();
            result.RowsRead = rows.Count;
            result.Status = "PASS";
            if (rows.Count == 0)
                report.Warnings.Add($"{name}: no rows available to materialize.");
        }
        catch (Exception error)
        {
            result.Status = "FAIL";
            report.Errors.Add(SafeFailure.From(name, error));
        }
    }

    internal static async Task ReadRelationships(ApplicationDbContext db, ProbeReport report)
    {
        await Check("Include Students.Department", async () =>
        {
            var rows = await db.Students.AsNoTracking().OrderBy(row => row.Id).Take(SampleLimit)
                .Include(row => row.Department).ToListAsync();
            return new("Include Students.Department", rows.Count,
                rows.LongCount(row => row.Department?.Id != row.DepartmentId));
        }, report);
        await Check("Include Faculties.Department", async () =>
        {
            var rows = await db.Faculties.AsNoTracking().OrderBy(row => row.Id).Take(SampleLimit)
                .Include(row => row.Department).ToListAsync();
            return new("Include Faculties.Department", rows.Count,
                rows.LongCount(row => row.Department?.Id != row.DepartmentId));
        }, report);
        await Check("Include Courses.Department/AssignedFaculty/PrerequisiteCourse", async () =>
        {
            var rows = await db.Courses.AsNoTracking().OrderBy(row => row.Id).Take(SampleLimit)
                .Include(row => row.Department).Include(row => row.AssignedFaculty).Include(row => row.PrerequisiteCourse).ToListAsync();
            return new("Include Courses.Department/AssignedFaculty/PrerequisiteCourse", rows.Count,
                rows.LongCount(row => row.Department?.Id != row.DepartmentId || row.AssignedFaculty?.Id != row.AssignedFacultyId || row.PrerequisiteCourse?.Id != row.PrerequisiteCourseId));
        }, report);
        await Check("Include Enrollments.Student/Course/Semester", async () =>
        {
            var rows = await db.Enrollments.AsNoTracking().OrderBy(row => row.Id).Take(SampleLimit)
                .Include(row => row.Student).Include(row => row.Course).Include(row => row.Semester).ToListAsync();
            return new("Include Enrollments.Student/Course/Semester", rows.Count,
                rows.LongCount(row => row.Student?.Id != row.StudentId || row.Course?.Id != row.CourseId || row.Semester?.Id != row.SemesterId));
        }, report);
        await Check("Include AcademicRecords.Student/Semester", async () =>
        {
            var rows = await db.AcademicRecords.AsNoTracking().OrderBy(row => row.Id).Take(SampleLimit)
                .Include(row => row.Student).Include(row => row.Semester).ToListAsync();
            return new("Include AcademicRecords.Student/Semester", rows.Count,
                rows.LongCount(row => row.Student?.Id != row.StudentId || row.Semester?.Id != row.SemesterId));
        }, report);
        await Check("Include Departments.Students/Faculties/Courses", async () =>
        {
            var rows = await db.Departments.AsNoTracking().AsSplitQuery().OrderBy(row => row.Id).Take(SampleLimit)
                .Include(row => row.Students).Include(row => row.Faculties).Include(row => row.Courses).ToListAsync();
            return new("Include Departments.Students/Faculties/Courses", rows.Count,
                rows.LongCount(row => row.Students.Any(child => child.DepartmentId != row.Id) || row.Faculties.Any(child => child.DepartmentId != row.Id) || row.Courses.Any(child => child.DepartmentId != row.Id)));
        }, report);
        await Check("Identity profile collection projections", async () =>
        {
            var rows = await db.Users.AsNoTracking().OrderBy(row => row.Id).Take(SampleLimit)
                .Select(row => new { StudentCount = row.Students.Count, FacultyCount = row.Faculties.Count })
                .ToListAsync();
            return new("Identity profile collection projections", rows.Count, 0);
        }, report);

        var orphanQueries = new (string Name, IQueryable<bool> Query)[]
        {
            ("Students.DepartmentId", db.Students.AsNoTracking().Where(row => !db.Departments.Any(parent => parent.Id == row.DepartmentId)).Select(_ => true)),
            ("Faculties.DepartmentId", db.Faculties.AsNoTracking().Where(row => !db.Departments.Any(parent => parent.Id == row.DepartmentId)).Select(_ => true)),
            ("Courses.DepartmentId", db.Courses.AsNoTracking().Where(row => !db.Departments.Any(parent => parent.Id == row.DepartmentId)).Select(_ => true)),
            ("Courses.AssignedFacultyId", db.Courses.AsNoTracking().Where(row => row.AssignedFacultyId != null && !db.Faculties.Any(parent => parent.Id == row.AssignedFacultyId)).Select(_ => true)),
            ("Courses.PrerequisiteCourseId", db.Courses.AsNoTracking().Where(row => row.PrerequisiteCourseId != null && !db.Courses.Any(parent => parent.Id == row.PrerequisiteCourseId)).Select(_ => true)),
            ("Enrollments.StudentId", db.Enrollments.AsNoTracking().Where(row => !db.Students.Any(parent => parent.Id == row.StudentId)).Select(_ => true)),
            ("Enrollments.CourseId", db.Enrollments.AsNoTracking().Where(row => !db.Courses.Any(parent => parent.Id == row.CourseId)).Select(_ => true)),
            ("Enrollments.SemesterId", db.Enrollments.AsNoTracking().Where(row => !db.Semesters.Any(parent => parent.Id == row.SemesterId)).Select(_ => true)),
            ("AcademicRecords.StudentId", db.AcademicRecords.AsNoTracking().Where(row => !db.Students.Any(parent => parent.Id == row.StudentId)).Select(_ => true)),
            ("AcademicRecords.SemesterId", db.AcademicRecords.AsNoTracking().Where(row => !db.Semesters.Any(parent => parent.Id == row.SemesterId)).Select(_ => true)),
            ("Students.UserId", db.Students.AsNoTracking().Where(row => row.UserId != null && !db.Users.Any(parent => parent.Id == row.UserId)).Select(_ => true)),
            ("Faculties.UserId", db.Faculties.AsNoTracking().Where(row => row.UserId != null && !db.Users.Any(parent => parent.Id == row.UserId)).Select(_ => true)),
            ("AspNetUserRoles.UserId", db.UserRoles.AsNoTracking().Where(row => !db.Users.Any(parent => parent.Id == row.UserId)).Select(_ => true)),
            ("AspNetUserRoles.RoleId", db.UserRoles.AsNoTracking().Where(row => !db.Roles.Any(parent => parent.Id == row.RoleId)).Select(_ => true)),
        };
        foreach (var (name, query) in orphanQueries)
            await Check("Orphans " + name, async () => new("Orphans " + name, 0, await query.LongCountAsync()), report);
    }

    internal static async Task Check(string stage, Func<Task<CheckResult>> query, ProbeReport report)
    {
        try { report.Checks.Add(await query()); }
        catch (Exception error) { report.Errors.Add(SafeFailure.From(stage, error)); }
    }
}
