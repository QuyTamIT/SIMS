using Microsoft.EntityFrameworkCore;
using SIMS.Application.Common;
using SIMS.Application.Workflows;

namespace SIMS.Persistence.Workflows;

public sealed class WorkQueueQueries(ApplicationDbContext db, IWorkflowStore workflows) : IWorkQueueQueries
{
    public async Task<WorkQueuePage> GetAsync(WorkflowActor actor, CancellationToken ct = default)
    {
        if (actor.Role is not ("Administrator" or "Faculty" or "Student") || !await workflows.AuthorizedAsync(actor, ct)) throw new ManagementInputException("Không có quyền xem tác vụ.");
        var items = new List<WorkQueueItem>();
        if (actor.Role == "Administrator")
        {
            items.Add(new("Sinh viên chưa liên kết tài khoản", await db.Students.AsNoTracking().CountAsync(p => !p.IsDeleted && p.UserId == null && p.Department != null && !p.Department.IsDeleted, ct), "Tìm hồ sơ chưa liên kết để cấp tài khoản hoặc liên kết Identity hiện có.", "/Admin/Students"));
            items.Add(new("Giảng viên chưa liên kết tài khoản", await db.Faculties.AsNoTracking().CountAsync(p => !p.IsDeleted && p.UserId == null && p.Department != null && !p.Department.IsDeleted, ct), "Kiểm tra email thực và chủ sở hữu trước khi cấp tài khoản.", "/Admin/Faculties"));
            items.Add(new("Môn chưa phân công", await db.Courses.AsNoTracking().CountAsync(c => !c.IsDeleted && c.AssignedFacultyId == null && c.Department != null && !c.Department.IsDeleted, ct), "Phân công theo Course hiện tại; chưa có lớp học phần hoặc lịch sử phân công.", "/Admin/Courses?Assignment=unassigned"));
            items.Add(new("Tài khoản chưa liên kết hồ sơ", await db.Users.AsNoTracking().CountAsync(u => u.IsActive && !db.Students.Any(s => s.UserId == u.Id) && !db.Faculties.Any(f => f.UserId == u.Id) && !db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == "Administrator")), ct), "Xử lý từ màn hình tài khoản; không tự đoán hồ sơ theo email.", "/Admin/Accounts?Linked=no"));
        }
        else
        {
            var ungraded = await workflows.ListAsync(actor, new(Graded: "no"), ct);
            items.Add(new(actor.Role == "Faculty" ? "Đăng ký đang chờ nhập điểm" : "Đăng ký chưa có điểm", ungraded.Page.Total,
                actor.Role == "Faculty" ? "Chỉ môn bạn phụ trách trong kỳ hoạt động; chọn môn và kỳ để nhập theo danh sách." : "Điểm do giảng viên hoặc quản trị viên cập nhật; chỉ xem dữ liệu của bạn.", actor.Role == "Faculty" ? "/Faculty/Grades?Graded=no" : "/Student/Grades?Graded=no"));
            if (actor.Role == "Student")
            {
                var eligible = await workflows.EligibleAsync(actor.UserId, null, null, ct: ct, onlyEligible: true);
                items.Add(new("Môn đủ điều kiện ở kỳ được chọn tự động", eligible.Courses.Total, eligible.State ?? "Điều kiện được kiểm tra lại khi đăng ký; không có cam kết lịch học hoặc sĩ số.", "/Student/Registration?onlyEligible=true"));
            }
        }
        return new(actor.Role, items);
    }
}
