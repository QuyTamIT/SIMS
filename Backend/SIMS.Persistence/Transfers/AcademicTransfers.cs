using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SIMS.Application.Academics;
using SIMS.Application.Common;
using SIMS.Application.Faculties;
using SIMS.Application.Students;
using SIMS.Application.Transfers;
using SIMS.Application.Workflows;

namespace SIMS.Persistence.Transfers;

public sealed class AcademicTransfers(ApplicationDbContext db, IStudentManagementService students, IFacultyManagementService faculties, IAcademicWorkflowService workflows, GradePolicy policy, IAcademicTransactions transactions) : IAcademicTransfers
{
    private async Task Authorize(string actor, CancellationToken ct)
    {
        if (!await db.Users.AsNoTracking().AnyAsync(u => u.Id == actor && u.IsActive && db.UserRoles.Any(ur => ur.UserId == actor && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == "Administrator")), ct)) throw new ManagementInputException("Không có quyền Import/Export.");
    }
    private static Guid Id(string s) => Guid.TryParse(s, out var value) ? value : throw new FormatException();
    private static DateTime Date(string s) => DateTime.ParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static DateTime? Version(string s) => string.IsNullOrEmpty(s) ? null : DateTime.ParseExact(s, "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    private static decimal Grade(string s) => decimal.Parse(s, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
    private static CreateStudentCommand Student(IReadOnlyList<string> v) => new(v[0], new(Date(v[1]), v[2], Date(v[3]), Id(v[4]), v[5]));
    private static CreateFacultyCommand Faculty(IReadOnlyList<string> v) => new(v[0], new(v[1], Date(v[2]), Id(v[3]), v[4]));
    public async Task<TransferPreview> PreviewAsync(string actor, string kind, byte[] bytes, CancellationToken ct = default)
    {
        await Authorize(actor, ct); var parsed = AcademicCsv.Parse(bytes, kind); var rows = new List<TransferRow>(); var codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var linked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < parsed.Count; i++)
        {
            ct.ThrowIfCancellationRequested(); var values = parsed[i]; var errors = new List<string>();
            if (values.Length != AcademicCsv.Headers(kind).Length) errors.Add("Số cột không đúng file mẫu.");
            else try
                {
                    if (kind == "Students") errors.AddRange((await students.ValidateCreateAsync(Student(values), ct)).Select(e => e.Key + ": " + e.Value));
                    if (kind == "Faculties") errors.AddRange((await faculties.ValidateCreateAsync(Faculty(values), ct)).Select(e => e.Key + ": " + e.Value));
                    var key = kind == "Grades" ? Id(values[0]).ToString() : values[0].Trim();
                    if (!codes.Add(key)) errors.Add("Mã/EnrollmentId bị trùng trong file.");
                    if (kind != "Grades" && !string.IsNullOrWhiteSpace(values[^1]) && !linked.Add(values[^1].Trim())) errors.Add("Tài khoản bị liên kết nhiều lần trong file.");
                    if (kind == "Grades")
                    {
                        var id = Id(values[0]); var grade = Grade(values[1]); var version = Version(values[2]); var row = await workflows.DetailsAsync(new(actor, "Administrator"), id, ct);
                        if (!policy.AllowWrites || !policy.Accepts(grade)) errors.Add("Điểm/chính sách không hợp lệ; không làm tròn.");
                        if (row == null || row.IsDeleted || !row.RelatedAvailable || !row.SemesterActive) errors.Add("Đăng ký hoặc học kỳ không cho phép nhập điểm.");
                        else { if (row.Grade.HasValue) errors.Add("Đã có điểm; CSV không tự ghi đè kết quả."); if (row.UpdatedAt != version) errors.Add("Phiên bản đã thay đổi; xuất/preview lại."); }
                    }
                }
                catch (Exception error) when (error is FormatException or OverflowException) { errors.Add("GUID, ngày (yyyy-MM-dd), điểm (dấu chấm) hoặc phiên bản (O) không hợp lệ."); }
            rows.Add(new(i + 2, values, errors));
        }
        return new(kind, AcademicCsv.Headers(kind), rows);
    }
    public async Task<TransferPreview> ImportAsync(string actor, string kind, byte[] bytes, CancellationToken ct = default)
    {
        await using var tx = await transactions.BeginAsync(ct);
        var preview = await PreviewAsync(actor, kind, bytes, ct); if (!preview.Valid) return preview;
        foreach (var row in preview.Rows)
        {
            var v = row.Values; var saved = kind switch
            {
                "Students" => (await students.CreateAsync(Student(v), ct)).Outcome == StudentOutcome.Saved,
                "Faculties" => (await faculties.CreateAsync(Faculty(v), ct)).Outcome == FacultyOutcome.Saved,
                "Grades" => (await workflows.GradeAsync(new(actor, "Administrator"), Id(v[0]), Grade(v[1]), Version(v[2]), ct)).Outcome == AcademicOutcome.Saved,
                _ => false
            };
            if (!saved) throw new InvalidOperationException("Import revalidation failed; transaction must roll back.");
        }
        await tx.CommitAsync(ct); return preview;
    }
    public async Task<byte[]> ExportAsync(string actor, string kind, CancellationToken ct = default)
    {
        var table=await ExportTableAsync(actor,kind,new TransferFilter(),ct);return AcademicCsv.Write(new[]{table.Headers}.Concat(table.Rows));
    }
    public async Task<TransferTable> ExportTableAsync(string actor,string kind,TransferFilter filter,CancellationToken ct=default)
    {
        await Authorize(actor, ct);var headers=AcademicCsv.Headers(kind);var rows=new List<IReadOnlyList<string>>();
        if(filter.Search?.Length>128||filter.DepartmentId==Guid.Empty||filter.CourseId==Guid.Empty||filter.SemesterId==Guid.Empty)throw new ManagementInputException("Bộ lọc export không hợp lệ.");
        var search=filter.Search?.Trim();
        static string D(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (kind == "Students")
        {
            var query=db.Students.AsNoTracking().Where(s=>!s.IsDeleted);if(filter.DepartmentId.HasValue)query=query.Where(s=>s.DepartmentId==filter.DepartmentId);if(!string.IsNullOrEmpty(search))query=query.Where(s=>s.StudentId.Contains(search)||db.Users.Any(u=>u.Id==s.UserId&&((u.Email!=null&&u.Email.Contains(search))||(u.FirstName+" "+u.LastName).Contains(search))));
            var data = await query.OrderBy(s => s.StudentId).ThenBy(s => s.Id).Take(5001).Select(s => new { s.StudentId, s.DateOfBirth, s.Address, s.EnrollmentDate, s.DepartmentId, s.UserId }).ToListAsync(ct);
            foreach (var s in data) rows.Add(new[] { s.StudentId, D(s.DateOfBirth), s.Address, D(s.EnrollmentDate), s.DepartmentId.ToString(), s.UserId ?? "" });
        }
        else if (kind == "Faculties")
        {
            var query=db.Faculties.AsNoTracking().Where(f=>!f.IsDeleted);if(filter.DepartmentId.HasValue)query=query.Where(f=>f.DepartmentId==filter.DepartmentId);if(!string.IsNullOrEmpty(search))query=query.Where(f=>f.FacultyId.Contains(search)||db.Users.Any(u=>u.Id==f.UserId&&((u.Email!=null&&u.Email.Contains(search))||(u.FirstName+" "+u.LastName).Contains(search))));
            var data = await query.OrderBy(f => f.FacultyId).ThenBy(f => f.Id).Take(5001).Select(f => new { f.FacultyId, f.Title, f.HireDate, f.DepartmentId, f.UserId }).ToListAsync(ct);
            foreach (var f in data) rows.Add(new[] { f.FacultyId, f.Title, D(f.HireDate), f.DepartmentId.ToString(), f.UserId ?? "" });
        }
        else
        {
            var query=db.Enrollments.AsNoTracking().Where(e=>!e.IsDeleted);if(filter.CourseId.HasValue)query=query.Where(e=>e.CourseId==filter.CourseId);if(filter.SemesterId.HasValue)query=query.Where(e=>e.SemesterId==filter.SemesterId);if(filter.DepartmentId.HasValue)query=query.Where(e=>e.Course!=null&&e.Course.DepartmentId==filter.DepartmentId);if(filter.OnlyBlankGrades)query=query.Where(e=>e.Grade==null);if(!string.IsNullOrEmpty(search))query=query.Where(e=>(e.Student!=null&&e.Student.StudentId.Contains(search))||(e.Course!=null&&(e.Course.Code.Contains(search)||e.Course.Title.Contains(search))));
            var data = await query.OrderBy(e => e.Id).Take(5001).Select(e => new { e.Id, e.Grade, e.UpdatedAt }).ToListAsync(ct);
            foreach (var e in data) rows.Add(new[] { e.Id.ToString(), e.Grade?.ToString("R", CultureInfo.InvariantCulture) ?? "", e.UpdatedAt?.ToString("O", CultureInfo.InvariantCulture) ?? "" });
        }
        if(rows.Count>5000)throw new ManagementInputException("Export tối đa 5000 dòng. Thu hẹp bộ lọc rồi thử lại.");return new(headers,rows);
    }
}
