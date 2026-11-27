using SIMS.Domain.Entities;
using SIMS.Persistence;

namespace SIMS.AuthenticationTests;

internal sealed class DashboardTestData
{
    internal Guid StudentId { get; } = Guid.NewGuid();
    internal Guid FacultyId { get; } = Guid.NewGuid();
    internal Guid OtherStudentId { get; } = Guid.NewGuid();
    internal Guid OtherFacultyId { get; } = Guid.NewGuid();

    internal void Seed(ApplicationDbContext db, string userId)
    {
        if (db.Database.ProviderName != "Microsoft.EntityFrameworkCore.InMemory")
            throw new InvalidOperationException("Synthetic data is permitted only in the in-memory test provider.");
        var department = new Department { Id = Guid.NewGuid(), Code = "TEST", Name = "Fixture department", Description = "Synthetic" };
        var student = new Student { Id = StudentId, StudentId = "SELF-STUDENT", UserId = userId, Address = "Synthetic", DepartmentId = department.Id };
        var other = new Student { Id = OtherStudentId, StudentId = "OTHER-STUDENT", UserId = "other-user", Address = "Synthetic", DepartmentId = department.Id };
        var faculty = new Faculty { Id = FacultyId, FacultyId = "SELF-FACULTY", UserId = userId, Title = "Lecturer", DepartmentId = department.Id };
        var otherFaculty = new Faculty { Id = OtherFacultyId, FacultyId = "OTHER-FACULTY", UserId = "other-user", Title = "Lecturer", DepartmentId = department.Id };
        var first = new Course { Id = Guid.NewGuid(), Code = "OWN-1", Title = "Owned course one", Description = "Synthetic", Credits = 3, AssignedFacultyId = faculty.Id, DepartmentId = department.Id };
        var second = new Course { Id = Guid.NewGuid(), Code = "OWN-2", Title = "Owned course two", Description = "Synthetic", Credits = 2, AssignedFacultyId = faculty.Id, DepartmentId = department.Id };
        var foreign = new Course { Id = Guid.NewGuid(), Code = "FOREIGN", Title = "Foreign course", Description = "Synthetic", Credits = 4, AssignedFacultyId = otherFaculty.Id, DepartmentId = department.Id };
        var deleted = new Course { Id = Guid.NewGuid(), Code = "DELETED", Title = "Deleted course", Description = "Synthetic", Credits = 4, AssignedFacultyId = faculty.Id, DepartmentId = department.Id, IsDeleted = true };
        var active = new Semester { Id = Guid.NewGuid(), Name = "Active fixture term", IsActive = true, StartDate = new DateTime(2026, 1, 1) };
        var past = new Semester { Id = Guid.NewGuid(), Name = "Past fixture term", IsActive = false, StartDate = new DateTime(2025, 1, 1) };
        var hiddenTerm = new Semester { Id = Guid.NewGuid(), Name = "Hidden fixture term", IsActive = true, IsDeleted = true };
        db.AddRange(department, student, other, faculty, otherFaculty, first, second, foreign, deleted, active, past, hiddenTerm);
        db.Enrollments.AddRange(
            Enrollment(student.Id, first.Id, active.Id, 7.5), Enrollment(student.Id, second.Id, active.Id, null),
            Enrollment(other.Id, first.Id, active.Id, 6), Enrollment(other.Id, foreign.Id, active.Id, 9),
            Enrollment(student.Id, first.Id, past.Id, 8), Enrollment(student.Id, deleted.Id, active.Id, 10),
            Enrollment(student.Id, first.Id, hiddenTerm.Id, 10));
        db.AcademicRecords.AddRange(
            new AcademicRecord { Id = Guid.NewGuid(), StudentId = student.Id, SemesterId = past.Id, GPA = 2.75, CPA = 3.12, AcademicStatus = "Stored fixture status" },
            new AcademicRecord { Id = Guid.NewGuid(), StudentId = other.Id, SemesterId = active.Id, GPA = 9, CPA = 9, AcademicStatus = "OTHER-RESULT" });
        db.SaveChanges();
        db.ChangeTracker.Clear();
    }
    private static Enrollment Enrollment(Guid student, Guid course, Guid semester, double? grade) =>
        new() { Id = Guid.NewGuid(), StudentId = student, CourseId = course, SemesterId = semester, Grade = grade };
}
