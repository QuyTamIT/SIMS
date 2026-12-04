using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Application.Academics;
using SIMS.Application.Accounts;
using SIMS.Domain.Entities;
using SIMS.Persistence;
using SIMS.Persistence.Identity;
using static SIMS.AuthenticationTests.AuthenticationSuite;

namespace SIMS.AuthenticationTests;

internal static class AccountRequestWorkflowSuite
{
    internal static async Task<int> Run()
    {
        await Check("Public RequestAccess submits pending request, rejects duplicates and never auto-provisions", async app =>
        {
            app.RealIdentity = true;
            app.Store.Roles.Clear();
            app.Store.Roles.Add("Administrator");

            Guid deptId;
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                deptId = db.Departments.Select(d => d.Id).First();
            }

            using var anon = app.Client();
            var formHtml = await anon.GetStringAsync("/Account/RequestAccess");
            var csrf = Token(formHtml);
            Expect(csrf.Length > 0, "Missing RequestAccess antiforgery token.");

            // Reject invalid payloads cleanly (single-word name, bad email, invalid role)
            var invalid = await anon.PostAsync("/Account/RequestAccess", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = csrf,
                ["FullName"] = "SingleWord",
                ["Email"] = "not-an-email",
                ["RequestedRole"] = "Administrator",
                ["AcademicCode"] = "SV001",
                ["DepartmentId"] = deptId.ToString()
            }));
            Expect(invalid.StatusCode == HttpStatusCode.BadRequest, "Invalid request payload should return 400.");

            // Valid Student submission
            var usersBefore = CountUsers(app);
            var ok = await anon.PostAsync("/Account/RequestAccess", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = csrf,
                ["FullName"] = "Nguyễn Minh Anh",
                ["Email"] = "minh.anh@example.edu.vn",
                ["RequestedRole"] = "Student",
                ["AcademicCode"] = "SV2026999",
                ["DepartmentId"] = deptId.ToString(),
                ["Note"] = "Cần kích hoạt tài khoản học kỳ mới."
            }));
            var okHtml = WebUtility.HtmlDecode(await ok.Content.ReadAsStringAsync());
            Expect(ok.StatusCode == HttpStatusCode.OK && okHtml.Contains("data-request-submitted=\"true\""), "Valid RequestAccess submission did not render confirmation.");
            Expect(CountUsers(app) == usersBefore, "Public submission must never auto-create Identity users.");

            // Duplicate pending request (same email or same role+code) must return 409 Conflict without creating second row
            var dupEmail = await anon.PostAsync("/Account/RequestAccess", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = csrf,
                ["FullName"] = "Nguyễn Minh Anh",
                ["Email"] = "MINH.ANH@example.edu.vn",
                ["RequestedRole"] = "Student",
                ["AcademicCode"] = "SV2026888",
                ["DepartmentId"] = deptId.ToString()
            }));
            Expect(dupEmail.StatusCode == HttpStatusCode.Conflict, "Duplicate pending email was not rejected.");

            var dupCode = await anon.PostAsync("/Account/RequestAccess", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = csrf,
                ["FullName"] = "Người Trùng Mã",
                ["Email"] = "khac@example.edu.vn",
                ["RequestedRole"] = "Student",
                ["AcademicCode"] = "sv2026999",
                ["DepartmentId"] = deptId.ToString()
            }));
            Expect(dupCode.StatusCode == HttpStatusCode.Conflict, "Duplicate pending role+code was not rejected.");

            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                Expect(db.AccountAccessRequests.Count(r => r.Status == AccountAccessRequestStatus.Pending) == 1, "Expected exactly 1 pending request.");
            }
        });

        await Check("Public RequestAccess enforces rate limiting on repeated submissions", async app =>
        {
            app.RealIdentity = true;
            using var anon = app.Client();
            var formHtml = await anon.GetStringAsync("/Account/RequestAccess");
            var csrf = Token(formHtml);

            var hit429 = false;
            for (var i = 0; i < 12; i++)
            {
                var res = await anon.PostAsync("/Account/RequestAccess", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = csrf,
                    ["FullName"] = $"Người Thử {i}",
                    ["Email"] = $"ratelimit{i}@example.edu.vn",
                    ["RequestedRole"] = "Student",
                    ["AcademicCode"] = $"RL{i:000}"
                }));
                if (res.StatusCode == HttpStatusCode.TooManyRequests)
                {
                    hit429 = true;
                    break;
                }
            }
            Expect(hit429, "Rate limiter did not return 429 TooManyRequests after repeated POST submissions.");
        });

        await Check("Unauthorized users cannot view, verify, approve or reject account requests", async app =>
        {
            app.RealIdentity = true;
            app.Store.Roles.Clear();
            app.Store.Roles.Add("Student");

            Guid requestId;
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var deptId = db.Departments.Select(d => d.Id).First();
                var svc = scope.ServiceProvider.GetRequiredService<IAccountAccessRequestService>();
                var sub = await svc.SubmitAsync(new("Phạm Bảo Ngọc", "baongoc@example.edu.vn", "Student", "UNAUTH-01", deptId, null));
                requestId = sub.RequestId!.Value;
            }

            using var anon = app.Client();
            Expect((await anon.GetAsync("/Admin/Accounts/Requests")).StatusCode == HttpStatusCode.Redirect, "Anonymous access allowed to Admin requests.");
            Expect((await anon.GetAsync($"/Admin/Accounts/Requests/{requestId}")).StatusCode == HttpStatusCode.Redirect, "Anonymous access allowed to Admin request detail.");

            using var student = app.Client();
            Expect(AuthCookie(await Login(student, app.Store.User.Email!, app.Store.Password)), "Student login failed.");
            Expect((await student.GetAsync("/Admin/Accounts/Requests")).StatusCode == HttpStatusCode.Forbidden, "Student accessed Admin requests list.");
            Expect((await student.GetAsync($"/Admin/Accounts/Requests/{requestId}")).StatusCode == HttpStatusCode.Forbidden, "Student accessed Admin request detail.");

            var homeHtml = await student.GetStringAsync("/Account/RequestAccess");
            var studentCsrf = Token(homeHtml);
            var verifyForbidden = await student.PostAsync($"/Admin/Accounts/Requests/{requestId}/Verify", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = studentCsrf,
                ["expectedVersion"] = "0"
            }));
            Expect(verifyForbidden.StatusCode == HttpStatusCode.Forbidden, "Student triggered Verify endpoint.");
        });

        await Check("Full E2E flow: Submit -> Admin Verify -> Approve -> Setup link -> First password -> Login + AuditLogs", async app =>
        {
            app.RealIdentity = true;
            app.Store.Roles.Clear();
            app.Store.Roles.Add("Administrator");
            app.AdditionalSecrets.Add(app.Store.Password);

            Guid deptId;
            Guid targetStudentId;
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                deptId = db.Departments.Select(d => d.Id).First();
                targetStudentId = Guid.NewGuid();
                db.Students.Add(new Student
                {
                    Id = targetStudentId,
                    StudentId = "SV-UNLINKED-01",
                    UserId = null,
                    Address = "Hà Nội",
                    DepartmentId = deptId,
                    CreatedAt = DateTime.UtcNow
                });
                db.SaveChanges();
            }

            // 1. Public submission
            using var anon = app.Client();
            var reqHtml = await anon.GetStringAsync("/Account/RequestAccess");
            var postReq = await anon.PostAsync("/Account/RequestAccess", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(reqHtml),
                ["FullName"] = "Trần Hoàng Minh",
                ["Email"] = "hoang.minh@example.edu.vn",
                ["RequestedRole"] = "Student",
                ["AcademicCode"] = "sv-unlinked-01",
                ["DepartmentId"] = deptId.ToString(),
                ["Note"] = "Sinh viên K26"
            }));
            Expect(postReq.StatusCode == HttpStatusCode.OK, "Public request submission failed.");

            Guid reqId;
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                reqId = db.AccountAccessRequests.Single(r => r.NormalizedAcademicCode == "SV-UNLINKED-01").Id;
            }

            // 2. Admin login & browse Requests tab + filter
            using var admin = app.Client();
            Expect(AuthCookie(await Login(admin, app.Store.User.Email!, app.Store.Password)), "Admin login failed.");
            var listHtml = WebUtility.HtmlDecode(await admin.GetStringAsync("/Admin/Accounts/Requests?Status=pending&Search=SV-UNLINKED-01"));
            Expect(listHtml.Contains("Trần Hoàng Minh") && listHtml.Contains(reqId.ToString()), "Admin requests tab missing submitted item.");

            // 3. Open Request Details & click Verify
            var detailUrl = $"/Admin/Accounts/Requests/{reqId}";
            var detailHtml = WebUtility.HtmlDecode(await admin.GetStringAsync(detailUrl));
            var version = HiddenInput(detailHtml, "ApproveExpectedVersion");
            Expect(version.Length > 0, "Missing request version token.");

            var verifyRes = await admin.PostAsync($"/Admin/Accounts/Requests/{reqId}/Verify", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(detailHtml),
                ["expectedVersion"] = version
            }));
            Expect(verifyRes.StatusCode == HttpStatusCode.Redirect, "Verify did not redirect.");

            // 4. Reload Request Details -> fail Approve if AdminPassword is wrong, do NOT echo password
            detailHtml = WebUtility.HtmlDecode(await admin.GetStringAsync(detailUrl));
            version = HiddenInput(detailHtml, "ApproveExpectedVersion");
            Expect(detailHtml.Contains("Đã xác minh khớp"), "Verified badge not shown.");

            const string wrongAdminPwd = "WrongAdminPwd!999";
            app.AdditionalSecrets.Add(wrongAdminPwd);
            var badPwdApprove = await admin.PostAsync($"/Admin/Accounts/Requests/{reqId}/Approve", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(detailHtml),
                ["ExpectedVersion"] = version,
                ["FirstName"] = "Trần Hoàng",
                ["LastName"] = "Minh",
                ["AdminPassword"] = wrongAdminPwd
            }));
            var badPwdHtml = WebUtility.HtmlDecode(await badPwdApprove.Content.ReadAsStringAsync());
            Expect(badPwdApprove.StatusCode == HttpStatusCode.BadRequest && !badPwdHtml.Contains(wrongAdminPwd), "Wrong admin password must return 400 and never echo password.");

            // 5. Concurrent approval simulation: grab second stale copy, approve first, ensure second gets 409 Conflict
            var approveOk = await admin.PostAsync($"/Admin/Accounts/Requests/{reqId}/Approve", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(badPwdHtml),
                ["ExpectedVersion"] = version,
                ["FirstName"] = "Trần Hoàng",
                ["LastName"] = "Minh",
                ["AdminPassword"] = app.Store.Password
            }));
            Expect(approveOk.StatusCode == HttpStatusCode.Redirect, "Valid Admin approve failed.");

            var staleApprove = await admin.PostAsync($"/Admin/Accounts/Requests/{reqId}/Approve", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(badPwdHtml),
                ["ExpectedVersion"] = version,
                ["FirstName"] = "Trần Hoàng",
                ["LastName"] = "Minh",
                ["AdminPassword"] = app.Store.Password
            }));
            Expect(staleApprove.StatusCode == HttpStatusCode.Conflict, "Concurrent stale approval must fail with 409 Conflict.");

            // 6. Admin opens created account details & generates one-time activation setup link
            var approvedDetailHtml = WebUtility.HtmlDecode(await admin.GetStringAsync(detailUrl));
            var createdUserIdMatch = Regex.Match(approvedDetailHtml, @"/Admin/Accounts/([^/""]+)/Details");
            Expect(createdUserIdMatch.Success, "Created account link not displayed after approval.");
            var createdUserId = createdUserIdMatch.Groups[1].Value;

            var accountDetailsHtml = WebUtility.HtmlDecode(await admin.GetStringAsync($"/Admin/Accounts/{createdUserId}/Details"));
            var accountVersion = HiddenInputByName(accountDetailsHtml, "version");
            var setupRes = await admin.PostAsync($"/Admin/Accounts/{createdUserId}/Setup", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(accountDetailsHtml),
                ["version"] = accountVersion
            }));
            var setupHtml = WebUtility.HtmlDecode(await setupRes.Content.ReadAsStringAsync());
            var linkMatch = Regex.Match(setupHtml, @"/Account/SetPassword#userId=([^&<\s""]+)&amp;token=([^<\s""]+)|/Account/SetPassword#userId=([^&<\s""]+)&token=([^<\s""]+)");
            Expect(setupRes.StatusCode == HttpStatusCode.OK && linkMatch.Success, "Setup activation link missing.");
            var setupToken = Uri.UnescapeDataString(linkMatch.Groups[2].Success ? linkMatch.Groups[2].Value : linkMatch.Groups[4].Value);
            var studentPwd = "MinhStudent!2026#Aa";
            app.AdditionalSecrets.Add(setupToken);
            app.AdditionalSecrets.Add(studentPwd);

            // 7. User opens /Account/SetPassword, sets initial password, then logs in & accesses Student portal
            using var recipient = app.Client();
            var setFormHtml = await recipient.GetStringAsync("/Account/SetPassword");
            var setPost = await recipient.PostAsync("/Account/SetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(setFormHtml),
                ["UserId"] = createdUserId,
                ["Token"] = setupToken,
                ["Password"] = studentPwd,
                ["ConfirmPassword"] = studentPwd
            }));
            var setDoneHtml = WebUtility.HtmlDecode(await setPost.Content.ReadAsStringAsync());
            Expect(setPost.StatusCode == HttpStatusCode.OK && setDoneHtml.Contains("Đã thiết lập mật khẩu") && !setDoneHtml.Contains(studentPwd), "Setting first password failed.");

            using var newStudentClient = app.Client();
            Expect(AuthCookie(await Login(newStudentClient, "hoang.minh@example.edu.vn", studentPwd)), "Newly provisioned student could not sign in.");
            var dashRes = await newStudentClient.GetAsync("/Student/Dashboard");
            Expect(dashRes.StatusCode == HttpStatusCode.OK, "Provisioned student could not open /Student/Dashboard.");

            // 8. Check DB state & AuditLogs contain zero secret leakage
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var req = db.AccountAccessRequests.Single(r => r.Id == reqId);
                var stu = db.Students.Single(s => s.Id == targetStudentId);
                Expect(req.Status == AccountAccessRequestStatus.Approved && req.CreatedUserId == createdUserId && req.LinkedProfileId == targetStudentId, "Request state/links invalid.");
                Expect(stu.UserId == createdUserId, "Student profile was not linked.");
                var actions = db.AuditLogs.Select(a => a.Action).ToList();
                foreach (var expected in new[] { "VerifyAccessRequest", "ApproveAccessRequest", "CreateAccount", "IssuePasswordSetup", "SetFirstPassword" })
                    Expect(actions.Contains(expected), "Missing AuditLog action: " + expected);

                var allAuditText = string.Join('\n', db.AuditLogs.Select(a => a.Changes)) + "\n" +
                                   string.Join('\n', db.AccountAccessRequestEvents.Select(e => e.Summary + " " + e.Detail));
                Expect(!allAuditText.Contains(studentPwd) && !allAuditText.Contains(setupToken) && !allAuditText.Contains(app.Store.Password),
                    "Sensitive secret leaked into AuditLogs or Event log!");
            }
        });

        await Check("Invalid profiles and rejection workflow allow clean resubmission afterwards", async app =>
        {
            app.RealIdentity = true;
            app.Store.Roles.Clear();
            app.Store.Roles.Add("Administrator");

            Guid deptId;
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                deptId = db.Departments.Select(d => d.Id).First();
            }

            // Submit request with nonexistent student ID + duplicate profile scenarios
            using var anon = app.Client();
            var reqHtml = await anon.GetStringAsync("/Account/RequestAccess");
            await anon.PostAsync("/Account/RequestAccess", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(reqHtml),
                ["FullName"] = "Lê Văn Sai Mã",
                ["Email"] = "le.saima@example.edu.vn",
                ["RequestedRole"] = "Student",
                ["AcademicCode"] = "SV-KHONG-TON-TAI",
                ["DepartmentId"] = deptId.ToString()
            }));

            Guid badReqId;
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                badReqId = db.AccountAccessRequests.Single(r => r.NormalizedAcademicCode == "SV-KHONG-TON-TAI").Id;
            }

            using var admin = app.Client();
            Expect(AuthCookie(await Login(admin, app.Store.User.Email!, app.Store.Password)), "Admin login failed.");

            var detailUrl = $"/Admin/Accounts/Requests/{badReqId}";
            var detailHtml = WebUtility.HtmlDecode(await admin.GetStringAsync(detailUrl));
            var version = HiddenInput(detailHtml, "ApproveExpectedVersion");

            // Attempt approve on invalid profile -> must fail 400 and create no user
            var usersBefore = CountUsers(app);
            var badApprove = await admin.PostAsync($"/Admin/Accounts/Requests/{badReqId}/Approve", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(detailHtml),
                ["ExpectedVersion"] = version,
                ["LastName"] = "Lê Văn",
                ["FirstName"] = "Sai Mã",
                ["AdminPassword"] = app.Store.Password
            }));
            Expect(badApprove.StatusCode == HttpStatusCode.BadRequest && CountUsers(app) == usersBefore, "Invalid profile was approved!");

            // Short rejection reason must fail 400
            var shortReject = await admin.PostAsync($"/Admin/Accounts/Requests/{badReqId}/Reject", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(detailHtml),
                ["ExpectedVersion"] = version,
                ["Reason"] = "No"
            }));
            Expect(shortReject.StatusCode == HttpStatusCode.BadRequest, "Short rejection reason was accepted.");

            // Valid rejection succeeds
            var goodReject = await admin.PostAsync($"/Admin/Accounts/Requests/{badReqId}/Reject", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(detailHtml),
                ["ExpectedVersion"] = version,
                ["Reason"] = "Không tìm thấy mã hồ sơ SV-KHONG-TON-TAI trong danh mục sinh viên."
            }));
            Expect(goodReject.StatusCode == HttpStatusCode.Redirect, "Valid rejection failed.");

            var rejectedHtml = WebUtility.HtmlDecode(await admin.GetStringAsync(detailUrl));
            Expect(rejectedHtml.Contains("Đã từ chối") && rejectedHtml.Contains("SV-KHONG-TON-TAI"), "Rejected reason not displayed.");

            // Same user can now re-submit a corrected request cleanly (because only Pending blocks duplicates)
            var retryRes = await anon.PostAsync("/Account/RequestAccess", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(reqHtml),
                ["FullName"] = "Lê Văn Đúng Mã",
                ["Email"] = "le.saima@example.edu.vn",
                ["RequestedRole"] = "Faculty",
                ["AcademicCode"] = "OTHER-FACULTY",
                ["DepartmentId"] = deptId.ToString()
            }));
            Expect(retryRes.StatusCode == HttpStatusCode.OK, "Resubmission after rejection failed.");
        });

        return await Complete("request-workflow-offline");
    }

    private static int CountUsers(TestApplication app)
    {
        using var scope = app.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Users.Count();
    }

    private static string HiddenInput(string html, string id)
        => Regex.Match(html, $"<input[^>]*id=\"{Regex.Escape(id)}\"[^>]*value=\"([^\"]*)\"").Groups[1].Value;

    private static string HiddenInputByName(string html, string name)
        => Regex.Match(html, $"<input[^>]*name=\"{Regex.Escape(name)}\"[^>]*value=\"([^\"]*)\"").Groups[1].Value;
}
