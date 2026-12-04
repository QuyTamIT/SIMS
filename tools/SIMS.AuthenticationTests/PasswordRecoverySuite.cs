using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Application.Accounts;
using SIMS.Domain.Entities;
using SIMS.Persistence;
using SIMS.Persistence.Identity;
using static SIMS.AuthenticationTests.AuthenticationSuite;

namespace SIMS.AuthenticationTests;

internal static class PasswordRecoverySuite
{
    internal static async Task<int> Run()
    {
        await Check("ForgotPassword enforces anti-enumeration generic responses, silent dedup and validation", async app =>
        {
            app.RealIdentity = true;
            app.Store.Roles.Clear();
            app.Store.Roles.Add("Administrator");

            using var scopeUser = app.Services.CreateScope();
            var userMgr = scopeUser.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var studentUser = new AppUser
            {
                UserName = "student.rec@example.invalid",
                Email = "student.rec@example.invalid",
                FirstName = "Sinh Viên",
                LastName = "Test",
                IsActive = true
            };
            await userMgr.CreateAsync(studentUser, "ValidPass!2026#Aa");
            await userMgr.AddToRoleAsync(studentUser, "Student");

            using var anon = app.Client();
            var formHtml = await anon.GetStringAsync("/Account/ForgotPassword");
            var csrf = Token(formHtml);

            // Invalid email syntax returns 400 format error
            var bad = await anon.PostAsync("/Account/ForgotPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = csrf,
                ["Email"] = "invalid-email"
            }));
            Expect(bad.StatusCode == HttpStatusCode.BadRequest, "Invalid email format should return 400.");

            // Valid submissions for (1) unknown email, (2) existing student, (3) duplicate pending, (4) admin email MUST all return identical 200 generic response
            var responses = new List<string>();
            foreach (var email in new[]
            {
                "nonexistent@example.invalid",
                "student.rec@example.invalid",
                "STUDENT.REC@example.invalid",
                app.Store.User.Email!
            })
            {
                var r = await anon.PostAsync("/Account/ForgotPassword", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = csrf,
                    ["Email"] = email,
                    ["AcademicCode"] = "SV001"
                }));
                var body = WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync());
                Expect(r.StatusCode == HttpStatusCode.OK && body.Contains("data-recovery-submitted=\"true\""),
                    "ForgotPassword failed to return generic 200 state for " + email);
                responses.Add(body);
            }

            Expect(responses.Distinct().Count() == 1, "ForgotPassword responses differed across emails/duplicates (enumeration leak)!");

            using var dbScope = app.Services.CreateScope();
            var db = dbScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var pendingStudentCount = db.PasswordResetRequests.Count(r => r.NormalizedEmail == "STUDENT.REC@EXAMPLE.INVALID" && r.Status == PasswordResetRequestStatus.Pending);
            Expect(pendingStudentCount == 1, "Duplicate ForgotPassword must silently deduplicate pending rows.");
            Expect(db.PasswordResetRequests.Single(r => r.NormalizedEmail == "STUDENT.REC@EXAMPLE.INVALID").SubmissionCount == 2,
                "SubmissionCount should track deduplicated resubmissions.");
        });

        await Check("ForgotPassword enforces rate limiting on repeated POSTs", async app =>
        {
            app.RealIdentity = true;
            using var anon = app.Client();
            var csrf = Token(await anon.GetStringAsync("/Account/ForgotPassword"));
            var hit429 = false;
            for (var i = 0; i < 12; i++)
            {
                var res = await anon.PostAsync("/Account/ForgotPassword", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = csrf,
                    ["Email"] = $"rl{i}@example.invalid"
                }));
                if (res.StatusCode == HttpStatusCode.TooManyRequests)
                {
                    hit429 = true;
                    break;
                }
            }
            Expect(hit429, "ForgotPassword rate limiter did not return 429.");
        });

        await Check("Unauthorized users cannot view/process Admin PasswordRequests or ResetPassword endpoints", async app =>
        {
            app.RealIdentity = true;
            app.Store.Roles.Clear();
            app.Store.Roles.Add("Student");

            Guid reqId;
            using (var scope = app.Services.CreateScope())
            {
                var svc = scope.ServiceProvider.GetRequiredService<IPasswordRecoveryService>();
                await svc.SubmitRequestAsync(new("target@example.invalid"));
                reqId = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().PasswordResetRequests.Single().Id;
            }

            using var anon = app.Client();
            Expect((await anon.GetAsync("/Admin/Accounts/PasswordRequests")).StatusCode == HttpStatusCode.Redirect, "Anon listed password requests.");
            Expect((await anon.GetAsync($"/Admin/Accounts/PasswordRequests/{reqId}")).StatusCode == HttpStatusCode.Redirect, "Anon viewed password request.");
            Expect((await anon.PostAsync("/Account/ChangePassword", new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode == HttpStatusCode.BadRequest ||
                   (await anon.GetAsync("/Account/ChangePassword")).StatusCode == HttpStatusCode.Redirect, "Anon accessed ChangePassword.");

            using var student = app.Client();
            Expect(AuthCookie(await Login(student, app.Store.User.Email!, app.Store.Password)), "Student login failed.");
            Expect((await student.GetAsync("/Admin/Accounts/PasswordRequests")).StatusCode == HttpStatusCode.Forbidden, "Student accessed Admin PasswordRequests.");
            Expect((await student.GetAsync($"/Admin/Accounts/PasswordRequests/{reqId}")).StatusCode == HttpStatusCode.Forbidden, "Student accessed Admin PasswordRequest details.");

            var settingsHtml = await student.GetStringAsync("/Student/Settings");
            var res = await student.PostAsync($"/Admin/Accounts/PasswordRequests/{reqId}/Verify", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(settingsHtml),
                ["expectedVersion"] = "0"
            }));
            Expect(res.StatusCode == HttpStatusCode.Forbidden, "Student triggered Verify on PasswordRequests.");
        });

        await Check("Admin eligibility blocks admin/unactivated/disabled/wrong-code and rejects with reason", async app =>
        {
            app.RealIdentity = true;
            app.Store.Roles.Clear();
            app.Store.Roles.Add("Administrator");

            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var um = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

                var noPwd = new AppUser { UserName = "nopwd@example.invalid", Email = "nopwd@example.invalid", FirstName = "No", LastName = "Pwd", IsActive = true };
                await um.CreateAsync(noPwd);
                await um.AddToRoleAsync(noPwd, "Student");

                var disabled = new AppUser { UserName = "disabled@example.invalid", Email = "disabled@example.invalid", FirstName = "Off", LastName = "User", IsActive = false };
                await um.CreateAsync(disabled, "ValidPwd!2026#Aa");
                await um.AddToRoleAsync(disabled, "Student");

                var wrongCodeUser = new AppUser { UserName = "student.code@example.invalid", Email = "student.code@example.invalid", FirstName = "Code", LastName = "User", IsActive = true };
                await um.CreateAsync(wrongCodeUser, "ValidPwd!2026#Aa");
                await um.AddToRoleAsync(wrongCodeUser, "Student");
                db.Students.Single(s => s.Id == app.Data.OtherStudentId).UserId = wrongCodeUser.Id;
                db.SaveChanges();
            }

            using var admin = app.Client();
            Expect(AuthCookie(await Login(admin, app.Store.User.Email!, app.Store.Password)), "Admin login failed.");

            using (var scope = app.Services.CreateScope())
            {
                var svc = scope.ServiceProvider.GetRequiredService<IPasswordRecoveryService>();
                foreach (var (email, code) in new[]
                {
                    (app.Store.User.Email!, (string?)null),
                    ("nopwd@example.invalid", null),
                    ("disabled@example.invalid", null),
                    ("missing@example.invalid", null),
                    ("student.code@example.invalid", "WRONG-CODE")
                })
                    await svc.SubmitRequestAsync(new(email, code));
            }

            List<Guid> ids;
            using (var scope = app.Services.CreateScope())
                ids = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().PasswordResetRequests.Select(r => r.Id).ToList();

            foreach (var id in ids)
            {
                var detailHtml = WebUtility.HtmlDecode(await admin.GetStringAsync($"/Admin/Accounts/PasswordRequests/{id}"));
                var ver = HiddenInput(detailHtml, "ApprovePwdExpectedVersion");
                var csrf = Token(detailHtml);
                var badApprove = await admin.PostAsync($"/Admin/Accounts/PasswordRequests/{id}/Approve", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = csrf,
                    ["ExpectedVersion"] = ver,
                    ["AdminPassword"] = app.Store.Password
                }));
                Expect(badApprove.StatusCode == HttpStatusCode.BadRequest, "Ineligible account reset approval succeeded: " + id);
            }

            // Reject the last request cleanly
            var lastId = ids.Last();
            var rejectPage = WebUtility.HtmlDecode(await admin.GetStringAsync($"/Admin/Accounts/PasswordRequests/{lastId}"));
            var rejectRes = await admin.PostAsync($"/Admin/Accounts/PasswordRequests/{lastId}/Reject", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(rejectPage),
                ["ExpectedVersion"] = HiddenInput(rejectPage, "RejectPwdExpectedVersion"),
                ["Reason"] = "Mã sinh viên không khớp hồ sơ đã liên kết."
            }));
            Expect(rejectRes.StatusCode == HttpStatusCode.Redirect, "Reject failed.");
        });

        await Check("Full recovery E2E: ForgotPassword -> Admin Verify & Issue -> Cross-flow isolation -> Reset -> Session invalidation -> Replay prevention -> AuditLog", async app =>
        {
            app.RealIdentity = true;
            app.Store.Roles.Clear();
            app.Store.Roles.Add("Administrator");
            app.AdditionalSecrets.Add(app.Store.Password);

            const string victimEmail = "victim.student@example.invalid";
            const string initialPwd = "InitialVictim!2026#Aa";
            const string newPwd = "RecoveredVictim!2026#Bb";
            app.AdditionalSecrets.Add(initialPwd);
            app.AdditionalSecrets.Add(newPwd);

            string victimId;
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var um = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
                var u = new AppUser { UserName = victimEmail, Email = victimEmail, FirstName = "Trần", LastName = "Minh Khôi", IsActive = true };
                await um.CreateAsync(u, initialPwd);
                await um.AddToRoleAsync(u, "Student");
                db.Students.Single(s => s.Id == app.Data.OtherStudentId).UserId = u.Id;
                await db.SaveChangesAsync();
                victimId = u.Id;
            }

            // Victim signs in BEFORE reset on Session A
            using var victimSessionA = app.Client();
            Expect(AuthCookie(await Login(victimSessionA, victimEmail, initialPwd)), "Victim pre-reset login failed.");
            Expect((await victimSessionA.GetAsync("/Student/Dashboard")).StatusCode == HttpStatusCode.OK, "Victim session A not valid initially.");

            // Submit ForgotPassword request
            using var anon = app.Client();
            var fpHtml = await anon.GetStringAsync("/Account/ForgotPassword");
            await anon.PostAsync("/Account/ForgotPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(fpHtml),
                ["Email"] = victimEmail,
                ["AcademicCode"] = "OTHER-STUDENT",
                ["Note"] = "Quên mật khẩu"
            }));

            Guid reqId;
            using (var scope = app.Services.CreateScope())
                reqId = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().PasswordResetRequests.Single().Id;

            using var admin = app.Client();
            Expect(AuthCookie(await Login(admin, app.Store.User.Email!, app.Store.Password)), "Admin login failed.");

            var detailHtml = WebUtility.HtmlDecode(await admin.GetStringAsync($"/Admin/Accounts/PasswordRequests/{reqId}"));
            var version = HiddenInput(detailHtml, "ApprovePwdExpectedVersion");

            // Wrong Admin password must fail 400 and never echo password
            const string wrongAdminPwd = "WrongAdminSecret!888";
            app.AdditionalSecrets.Add(wrongAdminPwd);
            var badAdminRes = await admin.PostAsync($"/Admin/Accounts/PasswordRequests/{reqId}/Approve", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(detailHtml),
                ["ExpectedVersion"] = version,
                ["AdminPassword"] = wrongAdminPwd
            }));
            var badAdminHtml = await badAdminRes.Content.ReadAsStringAsync();
            Expect(badAdminRes.StatusCode == HttpStatusCode.BadRequest && !badAdminHtml.Contains(wrongAdminPwd), "Wrong Admin password accepted or leaked.");

            // Valid Admin Approve issues single-use ResetPassword link AND invalidates Session A immediately
            var goodApprove = await admin.PostAsync($"/Admin/Accounts/PasswordRequests/{reqId}/Approve", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(detailHtml),
                ["ExpectedVersion"] = version,
                ["AdminPassword"] = app.Store.Password
            }));
            var approvedHtml = WebUtility.HtmlDecode(await goodApprove.Content.ReadAsStringAsync());
            var linkMatch = Regex.Match(approvedHtml, @"/Account/ResetPassword#userId=([^&<\s""]+)&amp;token=([^<\s""]+)|/Account/ResetPassword#userId=([^&<\s""]+)&token=([^<\s""]+)");
            Expect(goodApprove.StatusCode == HttpStatusCode.OK && linkMatch.Success, "Admin reset approval did not output ResetPassword link.");
            var resetToken = Uri.UnescapeDataString(linkMatch.Groups[2].Success ? linkMatch.Groups[2].Value : linkMatch.Groups[4].Value);
            app.AdditionalSecrets.Add(resetToken);

            // Concurrent duplicate approve using stale version gets 409 Conflict
            var staleApprove = await admin.PostAsync($"/Admin/Accounts/PasswordRequests/{reqId}/Approve", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(approvedHtml),
                ["ExpectedVersion"] = version,
                ["AdminPassword"] = app.Store.Password
            }));
            Expect(staleApprove.StatusCode == HttpStatusCode.Conflict, "Concurrent stale approval must return 409 Conflict.");

            // Cross-flow separation: Reset token rejected by first-time Activation endpoint (/Account/SetPassword)
            var setPwdHtml = await anon.GetStringAsync("/Account/SetPassword");
            var crossFlow = await anon.PostAsync("/Account/SetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(setPwdHtml),
                ["UserId"] = victimId,
                ["Token"] = resetToken,
                ["Password"] = newPwd,
                ["ConfirmPassword"] = newPwd
            }));
            Expect(!crossFlow.IsSuccessStatusCode || !WebUtility.HtmlDecode(await crossFlow.Content.ReadAsStringAsync()).Contains("Đã thiết lập mật khẩu"),
                "Reset token must NOT work on first-time activation endpoint.");

            // Weak password fails 400 cleanly, leaving token valid for corrected attempt
            var rpHtml = await anon.GetStringAsync("/Account/ResetPassword");
            var weakPost = await anon.PostAsync("/Account/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(rpHtml),
                ["UserId"] = victimId,
                ["Token"] = resetToken,
                ["Password"] = "short",
                ["ConfirmPassword"] = "short"
            }));
            Expect(weakPost.StatusCode == HttpStatusCode.BadRequest, "Weak password accepted on ResetPassword.");

            // Complete password reset
            var validReset = await anon.PostAsync("/Account/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(rpHtml),
                ["UserId"] = victimId,
                ["Token"] = resetToken,
                ["Password"] = newPwd,
                ["ConfirmPassword"] = newPwd
            }));
            var doneHtml = WebUtility.HtmlDecode(await validReset.Content.ReadAsStringAsync());
            Expect(validReset.StatusCode == HttpStatusCode.OK && doneHtml.Contains("Đã đặt lại mật khẩu thành công") && !doneHtml.Contains(newPwd),
                "ResetPassword completion failed or reflected password.");

            // Replay prevention: using exact same reset token again fails 400
            var replayPost = await anon.PostAsync("/Account/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(rpHtml),
                ["UserId"] = victimId,
                ["Token"] = resetToken,
                ["Password"] = newPwd + "1",
                ["ConfirmPassword"] = newPwd + "1"
            }));
            Expect(replayPost.StatusCode == HttpStatusCode.BadRequest, "Reused reset token must be rejected.");

            // Session Invalidation: Session A's old cookie MUST be rejected immediately
            Expect((await victimSessionA.GetAsync("/Student/Dashboard")).StatusCode == HttpStatusCode.Redirect,
                "Old Session A cookie was NOT invalidated after password reset!");

            // Old password cannot sign in; new password CAN sign in
            Expect(!AuthCookie(await Login(app.Client(), victimEmail, initialPwd)), "Old password still logs in.");
            using var victimSessionB = app.Client();
            Expect(AuthCookie(await Login(victimSessionB, victimEmail, newPwd)), "New password could not log in.");

            // AuditLog hygiene check
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var actions = db.AuditLogs.Select(a => a.Action).ToList();
                foreach (var expected in new[] { "SubmitPasswordRecoveryRequest", "ApprovePasswordRecoveryAndIssueLink", "CompletePasswordReset" })
                    Expect(actions.Contains(expected), "Missing AuditLog action: " + expected);
                var combined = string.Join('\n', db.AuditLogs.Select(a => a.Changes)) + "\n" +
                               string.Join('\n', db.PasswordResetRequestEvents.Select(e => e.Summary + " " + e.Detail));
                Expect(!combined.Contains(initialPwd) && !combined.Contains(newPwd) && !combined.Contains(resetToken) && !combined.Contains(app.Store.Password),
                    "Secrets leaked into AuditLogs or Events!");
            }
        });

        await Check("Expired Identity password recovery token is rejected", async _ =>
        {
            using var expApp = new TestApplication
            {
                RealIdentity = true,
                ExtraServices = services => services.Configure<PasswordRecoveryTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromMilliseconds(50))
            };
            expApp.Store.Roles.Clear();
            expApp.Store.Roles.Add("Administrator");

            string targetId;
            string token;
            using (var scope = expApp.Services.CreateScope())
            {
                var um = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
                var u = new AppUser { UserName = "exp@example.invalid", Email = "exp@example.invalid", FirstName = "Exp", LastName = "User", IsActive = true };
                await um.CreateAsync(u, "ValidPass!2026#Aa");
                await um.AddToRoleAsync(u, "Student");
                targetId = u.Id;

                var svc = scope.ServiceProvider.GetRequiredService<IPasswordRecoveryService>();
                var admin = await um.FindByIdAsync(expApp.Store.User.Id);
                var issued = await svc.IssueDirectResetAsync(expApp.Store.User.Id, u.Id, admin == null ? "" : u.ConcurrencyStamp ?? "", expApp.Store.Password);
                Expect(issued.Link != null, "Direct reset token failed to generate.");
                token = issued.Link!.Token;
            }

            await Task.Delay(150);

            using var anon = expApp.Client();
            var html = await anon.GetStringAsync("/Account/ResetPassword");
            var expiredRes = await anon.PostAsync("/Account/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(html),
                ["UserId"] = targetId,
                ["Token"] = token,
                ["Password"] = "NewExpired!2026#Bb",
                ["ConfirmPassword"] = "NewExpired!2026#Bb"
            }));
            Expect(expiredRes.StatusCode == HttpStatusCode.BadRequest, "Expired password reset token was accepted!");
        });

        await Check("Direct Admin Reset and Authenticated Settings ChangePassword + session invalidation across roles", async app =>
        {
            app.RealIdentity = true;
            app.Store.Roles.Clear();
            app.Store.Roles.Add("Administrator");

            const string facEmail = "fac.pwd@example.invalid";
            const string facPass1 = "FacultyPass!2026#Aa";
            const string facPass2 = "FacultyPass!2026#Bb";
            const string facPass3 = "FacultyPass!2026#Cc";
            app.AdditionalSecrets.Add(facPass1);
            app.AdditionalSecrets.Add(facPass2);
            app.AdditionalSecrets.Add(facPass3);

            string facId;
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var um = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
                var u = new AppUser { UserName = facEmail, Email = facEmail, FirstName = "Giảng Viên", LastName = "Đổi Mật Khẩu", IsActive = true };
                await um.CreateAsync(u, facPass1);
                await um.AddToRoleAsync(u, "Faculty");
                db.Faculties.Single(f => f.Id == app.Data.OtherFacultyId).UserId = u.Id;
                await db.SaveChangesAsync();
                facId = u.Id;
            }

            // Faculty logs in on two devices: Session1 and Session2
            using var facSession1 = app.Client();
            using var facSession2 = app.Client();
            Expect(AuthCookie(await Login(facSession1, facEmail, facPass1)), "Faculty Session1 login failed.");
            Expect(AuthCookie(await Login(facSession2, facEmail, facPass1)), "Faculty Session2 login failed.");

            var settingsHtml = WebUtility.HtmlDecode(await facSession1.GetStringAsync("/Faculty/Settings"));
            Expect(settingsHtml.Contains("data-change-password-form"), "Faculty Settings missing ChangePassword form.");

            // Wrong CurrentPassword fails 400 and does NOT invalidate Session2
            var badChange = await facSession1.PostAsync("/Account/ChangePassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(settingsHtml),
                ["ReturnUrl"] = "/Faculty/Settings",
                ["CurrentPassword"] = "WrongCurrent!999",
                ["NewPassword"] = facPass2,
                ["ConfirmPassword"] = facPass2
            }));
            Expect(badChange.StatusCode == HttpStatusCode.BadRequest, "Wrong CurrentPassword accepted.");
            Expect((await facSession2.GetAsync("/Faculty/Settings")).StatusCode == HttpStatusCode.OK, "Failed change invalidated another session.");

            // Valid ChangePassword keeps Session1 active (RefreshSignIn) AND invalidates Session2
            var goodChange = await facSession1.PostAsync("/Account/ChangePassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(settingsHtml),
                ["ReturnUrl"] = "/Faculty/Settings",
                ["CurrentPassword"] = facPass1,
                ["NewPassword"] = facPass2,
                ["ConfirmPassword"] = facPass2
            }));
            Expect(goodChange.StatusCode == HttpStatusCode.Redirect, "Valid ChangePassword failed.");
            Expect((await facSession1.GetAsync("/Faculty/Settings")).StatusCode == HttpStatusCode.OK, "Current session lost login after RefreshSignInAsync.");
            Expect((await facSession2.GetAsync("/Faculty/Settings")).StatusCode == HttpStatusCode.Redirect, "Other session cookie was NOT invalidated after ChangePassword!");

            // Admin Direct Reset from /Admin/Accounts/{id}/Details issues ResetLink for existing user
            using var admin = app.Client();
            Expect(AuthCookie(await Login(admin, app.Store.User.Email!, app.Store.Password)), "Admin login failed.");
            var accDetails = WebUtility.HtmlDecode(await admin.GetStringAsync($"/Admin/Accounts/{facId}/Details"));
            Expect(accDetails.Contains("data-confirm") && accDetails.Contains($"/Admin/Accounts/{facId}/ResetPassword"), "Admin Details missing ResetPassword panel.");

            var verMatch = Regex.Match(accDetails, @"action=""/Admin/Accounts/" + Regex.Escape(facId) + @"/ResetPassword""[^>]*>.*?name=""version"" value=""([^""]+)""", RegexOptions.Singleline);
            var directReset = await admin.PostAsync($"/Admin/Accounts/{facId}/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(accDetails),
                ["version"] = verMatch.Groups[1].Value,
                ["adminPassword"] = app.Store.Password
            }));
            var directHtml = WebUtility.HtmlDecode(await directReset.Content.ReadAsStringAsync());
            Expect(directReset.StatusCode == HttpStatusCode.OK && directHtml.Contains("/Account/ResetPassword#userId="), "Admin direct password reset failed.");
            Expect((await facSession1.GetAsync("/Faculty/Settings")).StatusCode == HttpStatusCode.Redirect, "Session1 was not invalidated after Admin direct reset.");
        });

        return await Complete("password-recovery-offline");
    }

    private static string HiddenInput(string html, string id)
        => Regex.Match(html, $"<input[^>]*id=\"{Regex.Escape(id)}\"[^>]*value=\"([^\"]*)\"").Groups[1].Value;
}
