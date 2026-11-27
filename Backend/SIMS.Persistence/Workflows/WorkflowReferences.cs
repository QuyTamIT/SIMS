using Microsoft.EntityFrameworkCore;
using SIMS.Application.Common;
using SIMS.Application.Courses;
using SIMS.Application.Workflows;

namespace SIMS.Persistence.Workflows;

public sealed partial class WorkflowStore
{
    public async Task<IReadOnlyList<AcademicReference>> ReferencesAsync(WorkflowActor actor, string kind, string? search, Guid? currentId = null, CancellationToken ct = default)
    {
        if (actor.Role != "Administrator" || !await AuthorizedAsync(actor, ct) || search?.Length > 128) throw new ManagementInputException("Không thể tải tham chiếu.");
        IQueryable<AcademicReference> rows = kind switch
        {
            "students" => from s in db.Students.AsNoTracking()
                          join u in db.Users.AsNoTracking() on s.UserId equals u.Id into users
                          from u in users.DefaultIfEmpty()
                          where !s.IsDeleted && s.Department != null && !s.Department.IsDeleted
                          select new AcademicReference { Id = s.Id, Label = s.StudentId + " · " + (u == null ? "Chưa liên kết" : u.FirstName + " " + u.LastName) },
            "courses" => db.Courses.AsNoTracking().Where(c => !c.IsDeleted && c.Department != null && !c.Department.IsDeleted).Select(c => new AcademicReference { Id = c.Id, Label = c.Code + " · " + c.Title }),
            "semesters" => db.Semesters.AsNoTracking().Where(s => !s.IsDeleted && s.IsActive).Select(s => new AcademicReference { Id = s.Id, Label = s.Name }),
            _ => throw new ManagementInputException("Loại tham chiếu không hợp lệ.")
        };
        var text = search?.Trim(); var filtered = string.IsNullOrEmpty(text) ? rows : rows.Where(r => r.Label.Contains(text));
        var result = await filtered.OrderBy(r => r.Label).ThenBy(r => r.Id).Take(50).ToListAsync(ct);
        if (currentId.HasValue && !result.Any(r => r.Id == currentId)) { var selected = await rows.SingleOrDefaultAsync(r => r.Id == currentId, ct); if (selected != null) result.Insert(0, selected); }
        return result;
    }
}
