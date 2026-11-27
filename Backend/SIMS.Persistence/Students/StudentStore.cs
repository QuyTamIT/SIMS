using SIMS.Application.Common;
using SIMS.Persistence.Common;
using SIMS.Persistence.Faculties;
using Microsoft.EntityFrameworkCore;
using SIMS.Application.Students;

namespace SIMS.Persistence.Students;

public sealed partial class StudentStore(ApplicationDbContext db, IFacultyTransactionFactory transactions) : IStudentStore
{
    private IQueryable<StudentSummary> Summaries =>
        from student in db.Students.AsNoTracking()
        join account in db.Users.AsNoTracking() on student.UserId equals account.Id into accounts
        from account in accounts.DefaultIfEmpty()
        join department in db.Departments.AsNoTracking() on student.DepartmentId equals department.Id into departments
        from department in departments.DefaultIfEmpty()
        select new StudentSummary
        {
            Id = student.Id,
            Code = student.StudentId,
            Name = account == null ? null : account.FirstName + " " + account.LastName,
            Email = account == null ? null : account.Email,
            UserId = student.UserId,
            AccountActive = account != null && account.IsActive,
            StudentRole = db.UserRoles.Any(ur => ur.UserId == student.UserId && db.Roles.Any(role => role.Id == ur.RoleId && role.Name == "Student")),
            LinkedProfiles = student.UserId == null ? 0 : db.Students.Count(other => other.UserId == student.UserId),
            DepartmentId = student.DepartmentId,
            Department = department == null ? "Khoa không khả dụng" : department.Name,
            DepartmentDeleted = department == null || department.IsDeleted,
            EnrollmentDate = student.EnrollmentDate,
            IsDeleted = student.IsDeleted
        };

    public async Task<PageResult<StudentSummary>> GetListAsync(StudentListQuery query, CancellationToken cancellationToken = default)
    {
        var rows = Summaries;
        if (query.Status != "all") rows = rows.Where(row => row.IsDeleted == (query.Status == "deleted"));
        if (query.DepartmentId is { } department) rows = rows.Where(row => row.DepartmentId == department);
        if (!string.IsNullOrEmpty(query.Search)) rows = rows.Where(row => row.Code.Contains(query.Search) ||
            (row.Name != null && row.Name.Contains(query.Search)) || (row.Email != null && row.Email.Contains(query.Search)));
        var ordered = (query.Sort, query.Descending) switch
        {
            ("name", false) => rows.OrderBy(row => row.Name),
            ("name", true) => rows.OrderByDescending(row => row.Name),
            ("email", false) => rows.OrderBy(row => row.Email),
            ("email", true) => rows.OrderByDescending(row => row.Email),
            ("department", false) => rows.OrderBy(row => row.Department),
            ("department", true) => rows.OrderByDescending(row => row.Department),
            ("enrollment", false) => rows.OrderBy(row => row.EnrollmentDate),
            ("enrollment", true) => rows.OrderByDescending(row => row.EnrollmentDate),
            (_, true) => rows.OrderByDescending(row => row.Code),
            _ => rows.OrderBy(row => row.Code)
        };
        return await QueryPaging.ReadAsync(ordered.ThenBy(row => row.Id), query.Page, query.PageSize, cancellationToken);
    }

    public async Task<StudentDetails?> GetDetailsAsync(Guid id, int enrollmentPage = 1, int resultPage = 1, CancellationToken cancellationToken = default)
    {
        var profile = await db.Students.AsNoTracking().Where(row => row.Id == id)
            .Select(row => new StudentProfile(row.Id, row.StudentId, row.UserId, row.DateOfBirth, row.Address,
                row.EnrollmentDate, row.DepartmentId, row.CreatedAt, row.UpdatedAt, row.IsDeleted)).SingleOrDefaultAsync(cancellationToken);
        if (profile is null) return null;
        var summary = await Summaries.SingleAsync(row => row.Id == id, cancellationToken);
        var enrollments = db.Enrollments.AsNoTracking().Where(row => row.StudentId == id);
        var results = db.AcademicRecords.AsNoTracking().Where(row => row.StudentId == id);
        var allEnrollments = await enrollments.CountAsync(cancellationToken);
        var allResults = await results.CountAsync(cancellationToken);
        var enrollmentRows = enrollments.Where(row => !row.IsDeleted).OrderByDescending(row => row.EnrollmentDate).ThenBy(row => row.Id)
            .Select(row => new StudentEnrollment(row.Id, row.Course == null ? "Môn không khả dụng" : row.Course.Code + " · " + row.Course.Title,
                row.Semester == null ? "Kỳ không khả dụng" : row.Semester.Name, row.EnrollmentDate, row.Grade,
                row.Course == null || row.Course.IsDeleted || row.Semester == null || row.Semester.IsDeleted));
        var resultRows = results.Where(row => !row.IsDeleted).OrderByDescending(row => row.Semester!.StartDate).ThenBy(row => row.Id)
            .Select(row => new StudentAcademicResult(row.Id, row.Semester == null ? "Kỳ không khả dụng" : row.Semester.Name,
                row.GPA, row.CPA, row.AcademicStatus, row.Semester == null || row.Semester.IsDeleted));
        return new(profile, summary, await QueryPaging.ReadAsync(enrollmentRows, enrollmentPage, 20, cancellationToken),
            await QueryPaging.ReadAsync(resultRows, resultPage, 20, cancellationToken), allEnrollments, allResults);
    }

    public async Task<IReadOnlyList<DepartmentOption>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
        => await db.Departments.AsNoTracking().OrderBy(row => row.Name).ThenBy(row => row.Id)
            .Select(row => new DepartmentOption(row.Id, row.Name, row.IsDeleted)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<IdentityAccountOption>> FindAccountsAsync(string? query, CancellationToken cancellationToken = default)
        => await db.Users.AsNoTracking().Where(user => user.IsActive &&
                db.UserRoles.Any(ur => ur.UserId == user.Id && db.Roles.Any(role => role.Id == ur.RoleId && role.Name == "Student")) &&
                !db.Students.Any(student => student.UserId == user.Id) &&
                ((user.FirstName + " " + user.LastName).Contains(query!) || (user.Email != null && user.Email.Contains(query!))))
            .OrderBy(user => user.Email).ThenBy(user => user.Id).Take(20)
            .Select(user => new IdentityAccountOption(user.Id, user.FirstName + " " + user.LastName, user.Email)).ToListAsync(cancellationToken);

}
