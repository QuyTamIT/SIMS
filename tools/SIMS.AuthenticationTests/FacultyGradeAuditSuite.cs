using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Application.Workflows;
using SIMS.Domain.Entities;
using SIMS.Persistence;
using SIMS.Web.Models.Faculties;
using static SIMS.AuthenticationTests.AuthenticationSuite;

namespace SIMS.AuthenticationTests;

internal static class FacultyGradeAuditSuite
{
    internal static async Task Run()
    {
        await Check("Faculty grade audit formatter handles known, missing, corrupt and unknown entries", _ =>
        {
            var t1 = new DateTime(2026, 12, 10, 8, 15, 30, DateTimeKind.Utc);
            var enroll = FacultyGradeAuditDisplay.Format(new AuditEntry(
                t1,
                "Enroll",
                JsonSerializer.Serialize(new { Before = (object?)null, After = new { IsDeleted = false, Grade = (double?)null, EnrollmentDate = t1 } })));
            Expect(enroll.ActionLabel == "Đăng ký môn" && enroll.Summary == "Đã đăng ký môn học" && enroll.TimestampText == "10/12/2026 08:15:30 UTC" && !enroll.IsNeutral,
                "Enroll audit formatting failed.");

            var reEnroll = FacultyGradeAuditDisplay.Format(new AuditEntry(t1, "ReEnroll", "{}"));
            Expect(reEnroll.ActionLabel == "Đăng ký lại" && reEnroll.Summary == "Đã đăng ký lại môn học" && !reEnroll.IsNeutral,
                "ReEnroll audit formatting failed.");

            var cancel = FacultyGradeAuditDisplay.Format(new AuditEntry(t1, "CancelEnrollment", "{}"));
            Expect(cancel.ActionLabel == "Hủy đăng ký" && cancel.Summary == "Đã hủy đăng ký môn học" && !cancel.IsNeutral,
                "CancelEnrollment audit formatting failed.");

            var t2 = new DateTime(2026, 12, 11, 9, 5, 1, DateTimeKind.Unspecified);
            var firstGrade = FacultyGradeAuditDisplay.Format(new AuditEntry(
                t2,
                "SetGrade",
                JsonSerializer.Serialize(new
                {
                    Before = new { IsDeleted = false, Grade = (double?)null, EnrollmentDate = t1 },
                    After = new { IsDeleted = false, Grade = 8.5, EnrollmentDate = t1 }
                })));
            Expect(firstGrade.ActionLabel == "Nhập điểm" &&
                   firstGrade.Summary == "Đã nhập điểm: Chưa có điểm → 8.5" &&
                   firstGrade.TimestampText == "11/12/2026 09:05:01 UTC" &&
                   !firstGrade.IsNeutral,
                "First SetGrade formatting failed.");

            var editGrade = FacultyGradeAuditDisplay.Format(new AuditEntry(
                t2,
                "SetGrade",
                JsonSerializer.Serialize(new
                {
                    Before = new { IsDeleted = false, Grade = 8.5, EnrollmentDate = t1 },
                    After = new { IsDeleted = false, Grade = 9.0, EnrollmentDate = t1 }
                })));
            Expect(editGrade.ActionLabel == "Sửa điểm" &&
                   editGrade.Summary == "Đã sửa điểm: 8.5 → 9" &&
                   !editGrade.IsNeutral,
                "Edit SetGrade formatting failed.");

            var clearGrade = FacultyGradeAuditDisplay.Format(new AuditEntry(
                t2,
                "SetGrade",
                JsonSerializer.Serialize(new
                {
                    Before = new { Grade = 8.5 },
                    After = new { Grade = (double?)null }
                })));
            Expect(clearGrade.ActionLabel == "Sửa điểm" && clearGrade.Summary == "Đã sửa điểm: 8.5 → Chưa có điểm",
                "Clear SetGrade formatting failed.");

            var sameGrade = FacultyGradeAuditDisplay.Format(new AuditEntry(
                t2,
                "SetGrade",
                "{\"before\":{\"grade\":8.50},\"after\":{\"grade\":8.5}}"));
            Expect(sameGrade.ActionLabel == "Cập nhật điểm" && sameGrade.Summary == "Đã cập nhật điểm: 8.5 → 8.5",
                "Same SetGrade formatting failed.");

            var malformedPayloads = new[]
            {
                "",
                "   ",
                "{broken",
                "plain legacy audit text",
                "{}",
                "null",
                "{\"After\":{\"Grade\":8.5}}",
                "{\"Before\":null,\"After\":{\"Grade\":8.5}}",
                "{\"Before\":{\"IsDeleted\":false},\"After\":{\"Grade\":8.5}}",
                "{\"Before\":{\"Grade\":\"oops\"},\"After\":{\"Grade\":9}}",
                "{\"Before\":{\"Grade\":true},\"After\":{\"Grade\":9}}"
            };
            foreach (var payload in malformedPayloads)
            {
                var item = FacultyGradeAuditDisplay.Format(new AuditEntry(t2, "SetGrade", payload));
                Expect(item.IsNeutral &&
                       item.ActionLabel == "Cập nhật điểm" &&
                       !item.Summary.Contains('{') &&
                       !item.Summary.Contains("8.5") &&
                       !item.Summary.Contains("9") &&
                       !item.Summary.Contains("Chưa có điểm →"),
                    $"Malformed SetGrade payload was not neutral: {payload}");
            }

            foreach (var unknownAction in new[] { "LegacyImport", "", "   ", null! })
            {
                var item = FacultyGradeAuditDisplay.Format(new AuditEntry(default, unknownAction, "{\"RawKey\":123}"));
                Expect(item.IsNeutral &&
                       item.ActionLabel == "Cập nhật dữ liệu" &&
                       item.TimestampText == "Không rõ thời gian" &&
                       !item.Summary.Contains('{') &&
                       !item.Summary.Contains("RawKey") &&
                       !item.Summary.Contains("123") &&
                       !item.Summary.Contains("LegacyImport"),
                    $"Unsupported action was not neutral: {unknownAction}");
            }

            var nullItem = FacultyGradeAuditDisplay.Format(null);
            Expect(nullItem.IsNeutral && nullItem.TimestampText == "Không rõ thời gian", "Null AuditEntry fallback failed.");
            return Task.CompletedTask;
        });

        await Check("Faculty grade edit page renders Enroll, first SetGrade and edited SetGrade cleanly without raw JSON", async app =>
        {
            using var client = await AcademicPortalSuite.Portal(app, "Faculty");
            Guid enrollmentId;
            var enrollTime = new DateTime(2026, 12, 10, 8, 15, 30, DateTimeKind.Utc);
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var enrollment = db.Enrollments
                    .Include(e => e.Course)
                    .Include(e => e.Semester)
                    .First(e => !e.IsDeleted && !e.Grade.HasValue && e.Semester!.IsActive && !e.Semester.IsDeleted && !e.Course!.IsDeleted && e.Course.AssignedFacultyId == app.Data.FacultyId);
                enrollmentId = enrollment.Id;
                db.AuditLogs.Add(new AuditLog
                {
                    Id = Guid.NewGuid(),
                    UserId = app.Store.User.Id,
                    Action = "Enroll",
                    EntityName = "Enrollment",
                    EntityId = enrollmentId.ToString(),
                    CreatedAt = enrollTime,
                    Changes = JsonSerializer.Serialize(new { Before = (object?)null, After = new { IsDeleted = false, Grade = (double?)null, enrollment.EnrollmentDate } })
                });
                await db.SaveChangesAsync();
            }

            var path = $"/Faculty/Grades/{enrollmentId}/Edit";
            var firstResponse = await StudentMutationSuite.Post(client, path, new() { ["Grade"] = "8.5" });
            Expect(firstResponse.StatusCode == HttpStatusCode.OK, "First grade POST failed.");
            var firstHtml = WebUtility.HtmlDecode(await firstResponse.Content.ReadAsStringAsync());
            AssertNoRawAuditJson(firstHtml);
            Expect(firstHtml.Contains("Đã nhập điểm: Chưa có điểm → 8.5"), "First grade audit summary missing.");
            Expect(firstHtml.Contains("Đã đăng ký môn học"), "Enroll audit summary missing.");
            Expect(firstHtml.Contains("10/12/2026 08:15:30 UTC"), "Enroll timestamp missing.");
            Expect(firstHtml.Contains("2 bản ghi"), "Audit count after first grade incorrect.");

            var editResponse = await StudentMutationSuite.Post(client, path, new() { ["Grade"] = "9" });
            Expect(editResponse.StatusCode == HttpStatusCode.OK, "Edit grade POST failed.");
            var editHtml = WebUtility.HtmlDecode(await editResponse.Content.ReadAsStringAsync());
            AssertNoRawAuditJson(editHtml);
            Expect(editHtml.Contains("Đã sửa điểm: 8.5 → 9"), "Edited grade audit summary missing.");
            Expect(editHtml.Contains("Đã nhập điểm: Chưa có điểm → 8.5"), "Previous first grade summary missing.");
            Expect(editHtml.Contains("Đã đăng ký môn học"), "Enroll summary missing after edit.");
            Expect(editHtml.Contains("3 bản ghi"), "Audit count after edit incorrect.");
        });

        await Check("Faculty grade edit page handles legacy, corrupt, unsupported and empty audit records safely", async app =>
        {
            using var client = await AcademicPortalSuite.Portal(app, "Faculty");
            Guid targetId;
            Guid emptyId;
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var owned = db.Enrollments
                    .Include(e => e.Course)
                    .Include(e => e.Semester)
                    .Where(e => !e.IsDeleted && e.Semester!.IsActive && !e.Semester.IsDeleted && !e.Course!.IsDeleted && e.Course.AssignedFacultyId == app.Data.FacultyId)
                    .OrderBy(e => e.Id)
                    .Take(2)
                    .ToList();
                targetId = owned[0].Id;
                emptyId = owned[1].Id;

                db.AuditLogs.AddRange(
                    new AuditLog
                    {
                        Id = Guid.NewGuid(),
                        UserId = "legacy-user",
                        Action = "SetGrade",
                        EntityName = "Enrollment",
                        EntityId = targetId.ToString(),
                        CreatedAt = new DateTime(2026, 11, 1, 9, 10, 11, DateTimeKind.Utc),
                        Changes = "{broken-legacy-json"
                    },
                    new AuditLog
                    {
                        Id = Guid.NewGuid(),
                        UserId = "legacy-user",
                        Action = "SetGrade",
                        EntityName = "Enrollment",
                        EntityId = targetId.ToString(),
                        CreatedAt = new DateTime(2026, 11, 2, 10, 20, 30, DateTimeKind.Utc),
                        Changes = "{\"After\":{\"Grade\":7.25}}"
                    },
                    new AuditLog
                    {
                        Id = Guid.NewGuid(),
                        UserId = "legacy-user",
                        Action = "LegacySync",
                        EntityName = "Enrollment",
                        EntityId = targetId.ToString(),
                        CreatedAt = new DateTime(2026, 11, 3, 11, 12, 13, DateTimeKind.Utc),
                        Changes = "{\"RawPayload\":\"SHOULD_NOT_APPEAR\"}"
                    });
                await db.SaveChangesAsync();
            }

            var response = await client.GetAsync($"/Faculty/Grades/{targetId}/Edit");
            Expect(response.StatusCode == HttpStatusCode.OK, "Legacy/corrupt audit page returned non-200.");
            var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
            AssertNoRawAuditJson(html);
            Expect(html.Contains("Cập nhật điểm") && html.Contains("Cập nhật dữ liệu"), "Neutral badges missing.");
            Expect(html.Contains("01/11/2026 09:10:11 UTC") &&
                   html.Contains("02/11/2026 10:20:30 UTC") &&
                   html.Contains("03/11/2026 11:12:13 UTC"), "Legacy audit timestamps missing.");
            Expect(!html.Contains("broken-legacy-json") &&
                   !html.Contains("SHOULD_NOT_APPEAR") &&
                   !html.Contains("RawPayload") &&
                   !html.Contains("LegacySync") &&
                   !html.Contains("7.25"), "Raw/incomplete legacy payload leaked into HTML.");

            var emptyResponse = await client.GetAsync($"/Faculty/Grades/{emptyId}/Edit");
            Expect(emptyResponse.StatusCode == HttpStatusCode.OK, "Empty audit page returned non-200.");
            var emptyHtml = WebUtility.HtmlDecode(await emptyResponse.Content.ReadAsStringAsync());
            Expect(emptyHtml.Contains("Chưa có nhật ký thay đổi trong ứng dụng") && emptyHtml.Contains("0 bản ghi"),
                "Empty audit state changed unexpectedly.");
        });
    }

    private static void AssertNoRawAuditJson(string html)
    {
        Expect(!html.Contains("audit-diff-box", StringComparison.Ordinal), "Legacy raw audit-diff-box class still rendered.");
        var timelineMatch = Regex.Match(html, "<div class=\"audit-timeline\">.*?</div>\\s*</div>\\s*</div>\\s*</div>", RegexOptions.Singleline);
        var section = timelineMatch.Success ? timelineMatch.Value : html;
        Expect(!section.Contains("\"Before\"", StringComparison.Ordinal) &&
               !section.Contains("\"After\"", StringComparison.Ordinal) &&
               !section.Contains("\"EnrollmentDate\"", StringComparison.Ordinal) &&
               !section.Contains("\"IsDeleted\"", StringComparison.Ordinal),
            "Raw audit JSON key leaked into HTML.");
    }
}
