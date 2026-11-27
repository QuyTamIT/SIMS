using Microsoft.EntityFrameworkCore;
using SIMS.Application.Courses;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Courses;

public sealed partial class CourseStore
{
    private IQueryable<Faculty> AvailableFaculties => db.Faculties.AsNoTracking().Where(f => !f.IsDeleted && f.Department != null && !f.Department.IsDeleted &&
        (f.UserId == null || (db.Users.Any(u => u.Id == f.UserId && u.IsActive) && db.UserRoles.Any(ur => ur.UserId == f.UserId && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == "Faculty")) && db.Faculties.Count(other => other.UserId == f.UserId) == 1)));
    public Task<bool> FacultyAvailableAsync(Guid id, CancellationToken ct) => AvailableFaculties.AnyAsync(f => f.Id == id, ct);
    public async Task<IReadOnlyList<AcademicReference>> ReferencesAsync(string kind, string? query, Guid? exceptId = null, Guid? currentId = null, CancellationToken ct = default)
    {
        IQueryable<AcademicReference> rows;
        if (kind == "faculty")
        {
            var eligible = AvailableFaculties;
            rows = from f in db.Faculties.AsNoTracking()
                   join u in db.Users.AsNoTracking() on f.UserId equals u.Id into users
                   from u in users.DefaultIfEmpty()
                   where (eligible.Any(ok => ok.Id == f.Id) || f.Id == currentId)
                   select new AcademicReference { Id = f.Id, Label = f.FacultyId + " · " + (u == null ? "Chưa liên kết tài khoản" : u.FirstName + " " + u.LastName), Available = eligible.Any(ok => ok.Id == f.Id) };
        }
        else rows = db.Courses.AsNoTracking().Where(c => c.Id != exceptId && ((!c.IsDeleted && c.Department != null && !c.Department.IsDeleted) || c.Id == currentId))
            .Select(c => new AcademicReference { Id = c.Id, Label = c.Code + " · " + c.Title, Available = !c.IsDeleted && c.Department != null && !c.Department.IsDeleted });
        var found = rows;
        if (!string.IsNullOrEmpty(query)) found = found.Where(r => r.Label.Contains(query));
        var page = await found.OrderBy(r => r.Label).ThenBy(r => r.Id).Take(50).ToListAsync(ct);
        if (currentId.HasValue && !page.Any(r => r.Id == currentId))
        {
            var selected = await rows.SingleOrDefaultAsync(r => r.Id == currentId, ct); if (selected != null) page.Insert(0, selected);
        }
        return page;
    }
}
