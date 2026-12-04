using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using SIMS.Application.Accounts;
using SIMS.Application.Notifications;
using SIMS.Domain.Entities;
using SIMS.Persistence;
using SIMS.Persistence.Identity;
using static SIMS.AuthenticationTests.AuthenticationSuite;

namespace SIMS.AuthenticationTests;

internal static class EmailNotificationSuite
{
    internal static async Task<int> Run()
    {
        await Check("Real loopback SMTP delivers Vietnamese Approval+Activation, Rejection and PasswordReset emails cleanly", async _ =>
        {
            await using var smtp = new LoopbackSmtpServer();
            smtp.Start();

            using var app = CreateSmtpApp(smtp.Port);
            app.RealIdentity = true;
            app.Store.Roles.Clear();
            app.Store.Roles.Add("Administrator");
            app.AdditionalSecrets.Add(app.Store.Password);

            Guid deptId;
            Guid studentProfileId;
            Guid existingStudentId;
            const string approveStudentEmail = "new.smtp.student@example.edu.vn";
            const string rejectStudentEmail = "reject.smtp.student@example.edu.vn";
            const string resetStudentEmail = "reset.smtp.student@example.edu.vn";
            const string existingInitPwd = "ExistingSmtp!2026#Aa";
            const string resetNewPwd = "ResetViaSmtp!2026#Bb";
            const string firstPwd = "ActivateSmtp!2026#Cc";
            app.AdditionalSecrets.Add(existingInitPwd);
            app.AdditionalSecrets.Add(resetNewPwd);
            app.AdditionalSecrets.Add(firstPwd);

            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var um = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
                deptId = db.Departments.Select(d => d.Id).First();

                studentProfileId = Guid.NewGuid();
                db.Students.Add(new Student
                {
                    Id = studentProfileId,
                    StudentId = "SV-SMTP-01",
                    UserId = null,
                    Address = "Hà Nội",
                    DepartmentId = deptId,
                    CreatedAt = DateTime.UtcNow
                });

                existingStudentId = Guid.NewGuid();
                var resetUser = new AppUser
                {
                    UserName = resetStudentEmail,
                    Email = resetStudentEmail,
                    FirstName = "Nguyễn",
                    LastName = "Văn Reset",
                    IsActive = true
                };
                await um.CreateAsync(resetUser, existingInitPwd);
                await um.AddToRoleAsync(resetUser, "Student");
                db.Students.Add(new Student
                {
                    Id = existingStudentId,
                    StudentId = "SV-SMTP-RST",
                    UserId = resetUser.Id,
                    Address = "Đà Nẵng",
                    DepartmentId = deptId,
                    CreatedAt = DateTime.UtcNow
                });
                await db.SaveChangesAsync();
            }

            // 1. Public users submit two access requests + one forgot-password request
            using var anon = app.Client();
            var reqForm = await anon.GetStringAsync("/Account/RequestAccess");
            await anon.PostAsync("/Account/RequestAccess", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(reqForm),
                ["FullName"] = "Phạm Thảo Vy",
                ["Email"] = approveStudentEmail,
                ["RequestedRole"] = "Student",
                ["AcademicCode"] = "SV-SMTP-01",
                ["DepartmentId"] = deptId.ToString()
            }));
            await anon.PostAsync("/Account/RequestAccess", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(reqForm),
                ["FullName"] = "Lê Chối Từ <test>",
                ["Email"] = rejectStudentEmail,
                ["RequestedRole"] = "Student",
                ["AcademicCode"] = "SV-INVALID-SMTP",
                ["DepartmentId"] = deptId.ToString()
            }));

            var fpForm = await anon.GetStringAsync("/Account/ForgotPassword");
            await anon.PostAsync("/Account/ForgotPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(fpForm),
                ["Email"] = resetStudentEmail,
                ["AcademicCode"] = "SV-SMTP-RST"
            }));

            Guid approveReqId, rejectReqId, pwdReqId;
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                approveReqId = db.AccountAccessRequests.Single(r => r.NormalizedAcademicCode == "SV-SMTP-01").Id;
                rejectReqId = db.AccountAccessRequests.Single(r => r.NormalizedAcademicCode == "SV-INVALID-SMTP").Id;
                pwdReqId = db.PasswordResetRequests.Single(r => r.NormalizedEmail == resetStudentEmail.ToUpperInvariant()).Id;
            }

            // 2. Admin approves first access request -> real SMTP activation+approval email sent
            using var admin = app.Client();
            Expect(AuthCookie(await Login(admin, app.Store.User.Email!, app.Store.Password)), "Admin login failed.");

            var approveDetail = WebUtility.HtmlDecode(await admin.GetStringAsync($"/Admin/Accounts/Requests/{approveReqId}"));
            var approveRes = await admin.PostAsync($"/Admin/Accounts/Requests/{approveReqId}/Approve", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(approveDetail),
                ["ExpectedVersion"] = HiddenInput(approveDetail, "ApproveExpectedVersion"),
                ["FirstName"] = "Phạm Thảo",
                ["LastName"] = "Vy",
                ["AdminPassword"] = app.Store.Password
            }));
            Expect(approveRes.StatusCode == HttpStatusCode.Redirect, "Request approve failed.");

            var activationMail = smtp.Captured.SingleOrDefault(m => m.Recipients.Contains(approveStudentEmail));
            Expect(activationMail != null, "Approval+Activation SMTP email was NOT delivered.");
            var actDecoded = DecodeAllParts(activationMail!.RawData);
            var actMatch = Regex.Match(actDecoded, @"/Account/SetPassword#userId=([^&<\s""]+)&(?:amp;)?token=([^<\s""]+)");
            Expect(actMatch.Success && actDecoded.Contains("Phạm Thảo Vy") && actDecoded.Contains("SV-SMTP-01"),
                "Activation SMTP email missing Vietnamese details or SetPassword link.");
            var actUserId = Uri.UnescapeDataString(actMatch.Groups[1].Value);
            var actToken = Uri.UnescapeDataString(actMatch.Groups[2].Value);
            app.AdditionalSecrets.Add(actToken);

            // Activate directly via link extracted from real SMTP message, then log in
            var setFormHtml = await anon.GetStringAsync("/Account/SetPassword");
            var activatePost = await anon.PostAsync("/Account/SetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(setFormHtml),
                ["UserId"] = actUserId,
                ["Token"] = actToken,
                ["Password"] = firstPwd,
                ["ConfirmPassword"] = firstPwd
            }));
            Expect(activatePost.StatusCode == HttpStatusCode.OK &&
                   WebUtility.HtmlDecode(await activatePost.Content.ReadAsStringAsync()).Contains("Đã thiết lập mật khẩu"),
                "Account activation from SMTP email link failed.");
            using var activatedStudent = app.Client();
            Expect(AuthCookie(await Login(activatedStudent, approveStudentEmail, firstPwd)), "Activated student could not login.");

            // 3. Admin rejects second request -> Rejection email with HTML-encoded malicious script tag
            smtp.RejectRcpt = true;
            var rejectDetail = WebUtility.HtmlDecode(await admin.GetStringAsync($"/Admin/Accounts/Requests/{rejectReqId}"));
            var rejectRes = await admin.PostAsync($"/Admin/Accounts/Requests/{rejectReqId}/Reject", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(rejectDetail),
                ["ExpectedVersion"] = HiddenInput(rejectDetail, "RejectExpectedVersion"),
                ["Reason"] = "Không tìm thấy hồ sơ <script>alert(1)</script> trong hệ thống."
            }));
            Expect(rejectRes.StatusCode == HttpStatusCode.Redirect, "Request reject failed.");

            var retryRoute = $"/Admin/Accounts/Requests/{rejectReqId}/ResendRejection";
            var retryPage = await admin.GetStringAsync($"/Admin/Accounts/Requests/{rejectReqId}");
            Expect(retryPage.Contains(retryRoute) && !smtp.Captured.Any(m => m.Recipients.Contains(rejectStudentEmail)),
                "A rejected recipient must leave the rejection available for retry.");
            smtp.RejectRcpt = false;
            for (var submission = 0; submission < 2; submission++)
            {
                using var retry = await admin.PostAsync(retryRoute, new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = Token(retryPage)
                }));
                Expect(retry.StatusCode == HttpStatusCode.Redirect, "Retry or its duplicate did not return to request details.");
            }
            var rejectMail = smtp.Captured.SingleOrDefault(m => m.Recipients.Contains(rejectStudentEmail));
            Expect(rejectMail != null, "Rejection SMTP email was NOT delivered.");
            var rejHtml = DecodeMimePart(rejectMail!.RawData, "text/html");
            Expect(rejHtml.Contains("chưa được phê duyệt", StringComparison.OrdinalIgnoreCase),
                "Rejection template missing Vietnamese rejection message.");
            Expect(!rejHtml.Contains("<script>alert(1)</script>", StringComparison.OrdinalIgnoreCase) &&
                   rejHtml.Contains("&lt;script&gt;alert(1)&lt;/script&gt;"),
                "HTML injection in rejection email was not escaped!");

            // 4. Victim logs in BEFORE reset -> Admin approves password recovery -> SMTP reset email sent & old cookie invalidated
            using var victimSessionOld = app.Client();
            Expect(AuthCookie(await Login(victimSessionOld, resetStudentEmail, existingInitPwd)), "Reset student initial login failed.");
            Expect((await victimSessionOld.GetAsync("/Student/Dashboard")).StatusCode == HttpStatusCode.OK, "Old session failed.");

            var pwdDetail = WebUtility.HtmlDecode(await admin.GetStringAsync($"/Admin/Accounts/PasswordRequests/{pwdReqId}"));
            var pwdApprove = await admin.PostAsync($"/Admin/Accounts/PasswordRequests/{pwdReqId}/Approve", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(pwdDetail),
                ["ExpectedVersion"] = HiddenInput(pwdDetail, "ApprovePwdExpectedVersion"),
                ["AdminPassword"] = app.Store.Password
            }));
            Expect(pwdApprove.StatusCode == HttpStatusCode.OK, "Password reset approve failed.");

            var resetMail = smtp.Captured.SingleOrDefault(m => m.Recipients.Contains(resetStudentEmail));
            Expect(resetMail != null, "Password reset SMTP email was NOT delivered.");
            var rstDecoded = DecodeAllParts(resetMail!.RawData);
            var rstMatch = Regex.Match(rstDecoded, @"/Account/ResetPassword#userId=([^&<\s""]+)&(?:amp;)?token=([^<\s""]+)");
            Expect(rstMatch.Success, "Reset SMTP email missing /Account/ResetPassword fragment link.");
            var rstUserId = Uri.UnescapeDataString(rstMatch.Groups[1].Value);
            var rstToken = Uri.UnescapeDataString(rstMatch.Groups[2].Value);
            app.AdditionalSecrets.Add(rstToken);

            // Old cookie MUST already be invalidated
            Expect((await victimSessionOld.GetAsync("/Student/Dashboard")).StatusCode == HttpStatusCode.Redirect,
                "Old cookie remained valid after password reset link issuance.");

            // Complete password reset using token from email
            var rpHtml = await anon.GetStringAsync("/Account/ResetPassword");
            var rpPost = await anon.PostAsync("/Account/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(rpHtml),
                ["UserId"] = rstUserId,
                ["Token"] = rstToken,
                ["Password"] = resetNewPwd,
                ["ConfirmPassword"] = resetNewPwd
            }));
            Expect(rpPost.StatusCode == HttpStatusCode.OK, "ResetPassword completion via emailed token failed.");
            Expect(AuthCookie(await Login(app.Client(), resetStudentEmail, resetNewPwd)), "New password from reset email could not log in.");

            // Verify DB tracking + zero secrets persisted anywhere in EmailDeliveries, AuditLogs, or logs
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                Expect(db.EmailDeliveries.Count(e => e.Status == EmailDeliveryStatus.Sent) == 3,
                    "Expected exactly 3 Sent records in EmailDeliveries.");
                var serializedDeliveries = string.Join('\n', db.EmailDeliveries.Select(d => d.Subject + " " + d.FailureReason + " " + d.IdempotencyKey));
                Expect(!serializedDeliveries.Contains(actToken) && !serializedDeliveries.Contains(rstToken) && !serializedDeliveries.Contains(app.Store.Password),
                    "Secrets leaked into EmailDeliveries!");
            }
            Expect(!app.SensitiveLogDetected, "Sensitive secret appeared in ILogger output!");
        });

        await Check("Failed email delivery preserves approved accounts, logs diagnostics and displays manual fallback", async _ =>
        {
            await using var smtp = new LoopbackSmtpServer { RejectRcpt = true };
            smtp.Start();

            using var app = CreateSmtpApp(smtp.Port);
            app.RealIdentity = true;
            app.Store.Roles.Clear();
            app.Store.Roles.Add("Administrator");
            app.AdditionalSecrets.Add(app.Store.Password);

            Guid deptId;
            Guid stuId;
            const string failEmail = "fail.smtp@example.edu.vn";
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                deptId = db.Departments.Select(d => d.Id).First();
                stuId = Guid.NewGuid();
                db.Students.Add(new Student
                {
                    Id = stuId,
                    StudentId = "SV-FAIL-EMAIL",
                    UserId = null,
                    Address = "Cần Thơ",
                    DepartmentId = deptId,
                    CreatedAt = DateTime.UtcNow
                });
                await db.SaveChangesAsync();
            }

            using var anon = app.Client();
            var reqHtml = await anon.GetStringAsync("/Account/RequestAccess");
            await anon.PostAsync("/Account/RequestAccess", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(reqHtml),
                ["FullName"] = "Trần Lỗi Gửi",
                ["Email"] = failEmail,
                ["RequestedRole"] = "Student",
                ["AcademicCode"] = "SV-FAIL-EMAIL",
                ["DepartmentId"] = deptId.ToString()
            }));

            Guid reqId;
            using (var scope = app.Services.CreateScope())
                reqId = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().AccountAccessRequests.Single().Id;

            using var admin = app.Client();
            Expect(AuthCookie(await Login(admin, app.Store.User.Email!, app.Store.Password)), "Admin login failed.");

            var reqDetailHtml = WebUtility.HtmlDecode(await admin.GetStringAsync($"/Admin/Accounts/Requests/{reqId}"));
            var approveRes = await admin.PostAsync($"/Admin/Accounts/Requests/{reqId}/Approve", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(reqDetailHtml),
                ["ExpectedVersion"] = HiddenInput(reqDetailHtml, "ApproveExpectedVersion"),
                ["FirstName"] = "Trần Lỗi",
                ["LastName"] = "Gửi",
                ["AdminPassword"] = app.Store.Password
            }));
            Expect(approveRes.StatusCode == HttpStatusCode.Redirect, "Approve must succeed even when SMTP rejects.");

            // Check DB: account WAS created and linked; email log recorded Failed
            string createdUserId;
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var req = db.AccountAccessRequests.Single(r => r.Id == reqId);
                var stu = db.Students.Single(s => s.Id == stuId);
                var failLog = db.EmailDeliveries.Single();
                Expect(req.Status == AccountAccessRequestStatus.Approved && !string.IsNullOrEmpty(req.CreatedUserId) && stu.UserId == req.CreatedUserId,
                    "Approved account or profile link was lost on SMTP failure!");
                Expect(failLog.Status == EmailDeliveryStatus.Failed && failLog.NotificationKind == EmailNotificationKind.AccountApprovalAndActivation &&
                       failLog.FailureCode == "SMTP_MailboxUnavailable" && smtp.Captured.Count == 0,
                    "The simulated RCPT 550 must record a failed attempt without capturing a message.");
                createdUserId = req.CreatedUserId!;
            }

            // UI RequestDetails shows failure alert, expandable details, and Resend button
            var afterFailHtml = WebUtility.HtmlDecode(await admin.GetStringAsync($"/Admin/Accounts/Requests/{reqId}"));
            Expect(afterFailHtml.Contains("Gửi thất bại") && afterFailHtml.Contains("data-email-log-toggle") && afterFailHtml.Contains("Gửi lại email kích hoạt"),
                "RequestDetails UI missing email failure diagnostics or resend button.");

            // Retrying resend while SMTP still down returns 200 AND preserves manual fallback link on screen!
            var resendFail = await admin.PostAsync($"/Admin/Accounts/Requests/{reqId}/ResendActivation", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(afterFailHtml)
            }));
            var resendFailHtml = WebUtility.HtmlDecode(await resendFail.Content.ReadAsStringAsync());
            Expect(resendFail.StatusCode == HttpStatusCode.OK && resendFailHtml.Contains("/Account/SetPassword#userId="),
                "Failed resend did not surface manual fallback link.");

            // Now fix SMTP -> retry succeeds!
            smtp.RejectRcpt = false;
            var resendOk = await admin.PostAsync($"/Admin/Accounts/{createdUserId}/ResendActivation", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(resendFailHtml)
            }));
            Expect(resendOk.StatusCode == HttpStatusCode.Redirect, "Resend after SMTP recovery did not succeed.");
            Expect(smtp.Captured.Count == 1 && smtp.Captured[0].Recipients.Contains(failEmail), "Retry did not send activation email.");
        });

        await Check("Expired activation token fails; resend issues fresh single-use link and enforces cooldown & hourly limit", async _ =>
        {
            // Part A: Short 50ms activation token expiry -> rejected on /Account/SetPassword, then valid after fresh resend
            using (var expApp = new TestApplication
            {
                RealIdentity = true,
                ExtraServices = s => s.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromMilliseconds(50))
            })
            {
                expApp.Store.Roles.Clear();
                expApp.Store.Roles.Add("Administrator");
                string userId;
                string expiredToken;
                using (var scope = expApp.Services.CreateScope())
                {
                    var um = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
                    var u = new AppUser { UserName = "exp.act@example.invalid", Email = "exp.act@example.invalid", FirstName = "Exp", LastName = "Act", IsActive = true };
                    await um.CreateAsync(u);
                    await um.AddToRoleAsync(u, "Student");
                    var am = scope.ServiceProvider.GetRequiredService<IAccountManagement>();
                    var setup = await am.IssueSetupAsync(expApp.Store.User.Id, u.Id, u.ConcurrencyStamp ?? "");
                    Expect(setup != null, "Initial setup link failed.");
                    userId = setup!.UserId;
                    expiredToken = setup.Token;
                }
                await Task.Delay(150);

                using var anon = expApp.Client();
                var form = await anon.GetStringAsync("/Account/SetPassword");
                var expPost = await anon.PostAsync("/Account/SetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = Token(form),
                    ["UserId"] = userId,
                    ["Token"] = expiredToken,
                    ["Password"] = "ExpiredTest!2026#Aa",
                    ["ConfirmPassword"] = "ExpiredTest!2026#Aa"
                }));
                Expect(expPost.StatusCode == HttpStatusCode.OK &&
                       !WebUtility.HtmlDecode(await expPost.Content.ReadAsStringAsync()).Contains("Đã thiết lập mật khẩu"),
                    "Expired activation token was accepted!");
            }

            // Part B: Cooldown blocks duplicate clicks WITHOUT revoking existing token
            using (var cdApp = new TestApplication
            {
                RealIdentity = true,
                ExtraServices = s => s.Configure<EmailOptions>(o => { o.CooldownSeconds = 60; o.MaxResendsPerHour = 5; })
            })
            {
                cdApp.Store.Roles.Clear();
                cdApp.Store.Roles.Add("Administrator");

                string uid;
                using (var scope = cdApp.Services.CreateScope())
                {
                    var um = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
                    var u = new AppUser { UserName = "cd.user@example.invalid", Email = "cd.user@example.invalid", FirstName = "Cooldown", LastName = "User", IsActive = true };
                    await um.CreateAsync(u);
                    await um.AddToRoleAsync(u, "Student");
                    uid = u.Id;
                }

                using var admin = cdApp.Client();
                Expect(AuthCookie(await Login(admin, cdApp.Store.User.Email!, cdApp.Store.Password)), "Admin login failed.");

                var detailsHtml = await admin.GetStringAsync($"/Admin/Accounts/{uid}/Details");
                var r1 = await admin.PostAsync($"/Admin/Accounts/{uid}/ResendActivation", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = Token(detailsHtml)
                }));
                Expect(r1.StatusCode == HttpStatusCode.Redirect && cdApp.EmailInbox.Messages.Count == 1, "First ResendActivation failed.");
                var linkMatch = Regex.Match(cdApp.EmailInbox.Messages[0].TextBody, @"/Account/SetPassword#userId=([^&\s]+)&token=([^\s]+)");
                Expect(linkMatch.Success, "Emailed activation link missing.");
                var token1 = Uri.UnescapeDataString(linkMatch.Groups[2].Value);

                // Immediate second resend hits 429 CooldownActive and preserves token1 validity!
                var details2 = await admin.GetStringAsync($"/Admin/Accounts/{uid}/Details");
                var r2 = await admin.PostAsync($"/Admin/Accounts/{uid}/ResendActivation", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = Token(details2)
                }));
                Expect(r2.StatusCode == HttpStatusCode.TooManyRequests && cdApp.EmailInbox.Messages.Count == 1,
                    "Duplicate resend inside cooldown was NOT blocked with 429.");

                using var anon = cdApp.Client();
                var setForm = await anon.GetStringAsync("/Account/SetPassword");
                var actOk = await anon.PostAsync("/Account/SetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = Token(setForm),
                    ["UserId"] = uid,
                    ["Token"] = token1,
                    ["Password"] = "KeepValid!2026#Aa",
                    ["ConfirmPassword"] = "KeepValid!2026#Aa"
                }));
                Expect(WebUtility.HtmlDecode(await actOk.Content.ReadAsStringAsync()).Contains("Đã thiết lập mật khẩu"),
                    "Cooldown block accidentally invalidated the previously sent valid activation link!");
            }

            // Part C: Zero cooldown + MaxResendsPerHour = 2 verifies invalidation of older tokens + 429 hourly cap + manual fallback
            using (var capApp = new TestApplication
            {
                RealIdentity = true,
                ExtraServices = s => s.Configure<EmailOptions>(o => { o.CooldownSeconds = 0; o.MaxResendsPerHour = 2; })
            })
            {
                capApp.Store.Roles.Clear();
                capApp.Store.Roles.Add("Administrator");

                string uid;
                using (var scope = capApp.Services.CreateScope())
                {
                    var um = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
                    var u = new AppUser { UserName = "cap.user@example.invalid", Email = "cap.user@example.invalid", FirstName = "Cap", LastName = "User", IsActive = true };
                    await um.CreateAsync(u);
                    await um.AddToRoleAsync(u, "Student");
                    uid = u.Id;
                }

                using var admin = capApp.Client();
                Expect(AuthCookie(await Login(admin, capApp.Store.User.Email!, capApp.Store.Password)), "Admin login failed.");

                var detailsHtml = await admin.GetStringAsync($"/Admin/Accounts/{uid}/Details");
                await admin.PostAsync($"/Admin/Accounts/{uid}/ResendActivation", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = Token(detailsHtml)
                }));
                await admin.PostAsync($"/Admin/Accounts/{uid}/ResendActivation", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = Token(detailsHtml)
                }));
                var r3 = await admin.PostAsync($"/Admin/Accounts/{uid}/ResendActivation", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = Token(detailsHtml)
                }));
                Expect(r3.StatusCode == HttpStatusCode.TooManyRequests && capApp.EmailInbox.Messages.Count == 2,
                    "Hourly resend cap was NOT enforced.");

                var oldToken = Uri.UnescapeDataString(Regex.Match(capApp.EmailInbox.Messages[0].TextBody, @"token=([^\s]+)").Groups[1].Value);
                var latestToken = Uri.UnescapeDataString(Regex.Match(capApp.EmailInbox.Messages[1].TextBody, @"token=([^\s]+)").Groups[1].Value);

                // Old token MUST be invalidated by resend #2
                using var anon = capApp.Client();
                var setForm = await anon.GetStringAsync("/Account/SetPassword");
                var tryOld = await anon.PostAsync("/Account/SetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = Token(setForm),
                    ["UserId"] = uid,
                    ["Token"] = oldToken,
                    ["Password"] = "LatestWin!2026#Aa",
                    ["ConfirmPassword"] = "LatestWin!2026#Aa"
                }));
                Expect(!WebUtility.HtmlDecode(await tryOld.Content.ReadAsStringAsync()).Contains("Đã thiết lập mật khẩu"),
                    "Superseded older activation token still worked!");

                // Latest token works cleanly
                var tryNew = await anon.PostAsync("/Account/SetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = Token(setForm),
                    ["UserId"] = uid,
                    ["Token"] = latestToken,
                    ["Password"] = "LatestWin!2026#Aa",
                    ["ConfirmPassword"] = "LatestWin!2026#Aa"
                }));
                Expect(WebUtility.HtmlDecode(await tryNew.Content.ReadAsStringAsync()).Contains("Đã thiết lập mật khẩu"),
                    "Latest resent activation token failed.");
            }
        });

        await Check("DevelopmentPickup writes .eml files; Production blocks Dev providers; endpoints enforce auth & CSRF", async app =>
        {
            // Part A: DevelopmentPickup mode writes real .eml without network
            var pickupTemp = Path.Combine(Path.GetTempPath(), "SIMS-PickupTest-" + Guid.NewGuid().ToString("N"));
            try
            {
                using (var pickupApp = new TestApplication
                {
                    RealIdentity = true,
                    UseRealEmailSender = true,
                    ExtraServices = s => s.Configure<EmailOptions>(o =>
                    {
                        o.Provider = "DevelopmentPickup";
                        o.PickupDirectory = pickupTemp;
                        o.FromEmail = "dev-noreply@sims.local";
                        o.FromName = "SIMS Dev Test";
                    })
                })
                {
                    using var scope = pickupApp.Services.CreateScope();
                    var sender = scope.ServiceProvider.GetRequiredService<IEmailSender>();
                    var res = await sender.SendAsync(new("dev@example.local", "Sinh Viên", "[SIMS] Test EML", "<p>Xin chào</p>", "Xin chào"));
                    Expect(res.Succeeded && res.Provider == "DevelopmentPickup", "DevelopmentPickup failed.");
                    Expect(Directory.GetFiles(pickupTemp, "*.eml").Length == 1, "Expected 1 .eml file in pickup folder.");
                }
            }
            finally
            {
                if (Directory.Exists(pickupTemp))
                    Directory.Delete(pickupTemp, recursive: true);
            }

            // Part B: Production environment rejects DevelopmentPickup & Mock providers
            using (var prodApp = new TestApplication("Production", SecuritySuite.TrustedConnection)
            {
                UseRealEmailSender = true,
                ExtraServices = s => s.Configure<EmailOptions>(o =>
                {
                    o.Provider = "DevelopmentPickup";
                    o.FromEmail = "noreply@sims.edu.vn";
                })
            })
            {
                using var scope = prodApp.Services.CreateScope();
                var sender = scope.ServiceProvider.GetRequiredService<IEmailSender>();
                var res = await sender.SendAsync(new("prod@example.local", "Test", "Sub", "<p>Hi</p>", "Hi"));
                Expect(!res.Succeeded && res.ErrorCode == "UNSAFE_PROVIDER_IN_PRODUCTION",
                    "Production allowed DevelopmentPickup email provider!");
            }

            // Part C: Unauthorized and non-Admin roles cannot invoke resend endpoints
            app.RealIdentity = true;
            app.Store.Roles.Clear();
            app.Store.Roles.Add("Student");
            using var anon = app.Client();
            Expect((await anon.PostAsync($"/Admin/Accounts/{Guid.NewGuid()}/ResendActivation", new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode
                   is HttpStatusCode.BadRequest or HttpStatusCode.Redirect, "Anon accessed resend endpoint.");
            using var stu = app.Client();
            Expect(AuthCookie(await Login(stu, app.Store.User.Email!, app.Store.Password)), "Student login failed.");
            var stuHome = await stu.GetStringAsync("/Account/RequestAccess");
            Expect((await stu.PostAsync($"/Admin/Accounts/{app.Store.User.Id}/ResendActivation", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(stuHome)
            }))).StatusCode == HttpStatusCode.Forbidden, "Student invoked Admin ResendActivation endpoint!");
        });

        await Check("Overlapping rejection retries submit only one message to the transport", async app =>
        {
            var sender = new PausedSender();
            app.ExtraServices = s => s.AddSingleton<IEmailSender>(sender);
            var id = Guid.NewGuid();
            async Task<EmailDispatchResult> Send()
            {
                using var scope = app.Services.CreateScope();
                return await scope.ServiceProvider.GetRequiredService<IAccountNotificationService>()
                    .SendAccountRejectedEmailAsync(app.Store.User.Id, "Admin", id, "retry@example.invalid",
                        "Test Recipient", "Student", "S-01", "Fixture reason", "https://portal.sims.test", isManualRetry: true);
            }
            var first = Send();
            try
            {
                await sender.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
                var other = await Send().WaitAsync(TimeSpan.FromSeconds(5));
                Expect(sender.Calls == 1 && other.Outcome != EmailDispatchOutcome.Sent, "Second retry reached the transport.");
            }
            finally
            {
                sender.Resume.TrySetResult();
                await first;
            }
            Expect((await first).Outcome == EmailDispatchOutcome.Sent && (await Send()).Outcome == EmailDispatchOutcome.DuplicateSuppressed,
                "Accepted delivery was not retained.");
        });

        await Check("Concurrent activation resend leaves the first email token usable", async app =>
        {
            app.RealIdentity = true;
            app.Store.Roles.Clear();
            app.Store.Roles.Add("Administrator");
            var sender = new PausedSender();
            app.ExtraServices = s => s.AddSingleton<IEmailSender>(sender);
            string userId;
            using (var scope = app.Services.CreateScope())
            {
                var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
                var user = new AppUser { UserName = "resend@example.invalid", Email = "resend@example.invalid",
                    FirstName = "Test", LastName = "Recipient", IsActive = true };
                Expect((await users.CreateAsync(user)).Succeeded && (await users.AddToRoleAsync(user, "Student")).Succeeded, "Fixture creation failed.");
                userId = user.Id;
            }
            async Task<EmailDispatchResult> Resend()
            {
                using var scope = app.Services.CreateScope();
                return await scope.ServiceProvider.GetRequiredService<IAccountNotificationService>()
                    .ResendActivationEmailAsync(app.Store.User.Id, userId, null, "https://portal.sims.test");
            }
            var first = Resend();
            try
            {
                await sender.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
                Expect((await Resend()).Outcome == EmailDispatchOutcome.CooldownActive && sender.Calls == 1,
                    "Concurrent resend was not suppressed.");
            }
            finally { sender.Resume.TrySetResult(); await first; }
            var issued = await first;
            Expect(issued.Outcome == EmailDispatchOutcome.Sent, "First resend failed.");
            var encoded = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(new Uri("https://portal.sims.test" +
                issued.FallbackRelativeLink).Fragment[1..])["token"].ToString();
            using var verify = app.Services.CreateScope();
            Expect(await verify.ServiceProvider.GetRequiredService<IAccountManagement>().SetFirstPasswordAsync(userId, encoded, app.Store.Password),
                "The second resend revoked the link already being delivered.");
        });

        await Check("A history write failure after transport acceptance is reported without resending", async app =>
        {
            var database = $"EmailHistoryFailure-{Guid.NewGuid():N}";
            app.ExtraServices = services =>
            {
                services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
                services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(database)
                    .AddInterceptors(app.ConnectionGuard, new RejectDeliveryHistoryWrite()));
            };
            using var scope = app.Services.CreateScope();
            var notifications = scope.ServiceProvider.GetRequiredService<IAccountNotificationService>();
            var result = await notifications.SendAccountRejectedEmailAsync(app.Store.User.Id, "Test Admin", Guid.NewGuid(),
                "history@example.invalid", "Test Recipient", "Student", "S-01", "Fixture reason", "https://portal.sims.test");
            Expect(app.EmailInbox.Messages.Count == 1 && result.Outcome == EmailDispatchOutcome.Failed &&
                   result.Delivery == null && result.Message.Contains("đã tiếp nhận email") && result.Message.Contains("Không thể lưu lịch sử"),
                "An unrecorded send was reported as a successful delivery history entry.");
        });

        foreach (var configuredOrigin in new[] { "", "http://portal.sims.test", "https://portal.sims.test" })
        {
            var sendsEmail = configuredOrigin.StartsWith("https://", StringComparison.Ordinal);
            var scenario = sendsEmail ? "configured HTTPS" : configuredOrigin.Length == 0 ? "missing origin" : "insecure origin";
            await Check($"Production reset email and manual handoff with {scenario}", async app =>
            {
                app.RealIdentity = true;
                app.Store.Roles.Clear();
                app.Store.Roles.Add("Administrator");
                app.ExtraServices = services => services.Configure<EmailOptions>(o => o.PublicBaseUrl = configuredOrigin);
                string userId, version;
                using (var scope = app.Services.CreateScope())
                {
                    var manager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
                    var user = new AppUser { UserName = "handoff@example.invalid", Email = "handoff@example.invalid", FirstName = "Manual", LastName = "Handoff", IsActive = true };
                    Expect((await manager.CreateAsync(user, app.Store.Password)).Succeeded, "Fixture creation failed.");
                    Expect((await manager.AddToRoleAsync(user, "Student")).Succeeded, "Fixture role assignment failed.");
                    userId = user.Id;
                    version = user.ConcurrencyStamp!;
                }

                using var admin = app.Client();
                Expect(AuthCookie(await Login(admin, app.Store.User.Email!, app.Store.Password)), "Admin sign-in failed.");
                var detail = await admin.GetStringAsync($"/Admin/Accounts/{userId}/Details");
                using var response = await admin.PostAsync($"/Admin/Accounts/{userId}/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = Token(detail), ["version"] = version, ["adminPassword"] = app.Store.Password
                }));
                var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
                var link = Regex.Match(html, @"/Account/ResetPassword#userId=([^&<\s]+)&token=([^<\s]+)");
                Expect(response.StatusCode == HttpStatusCode.OK && link.Success, "Admin did not receive the manual reset link.");
                using var verification = app.Services.CreateScope();
                var db = verification.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var delivery = await db.EmailDeliveries.SingleAsync();
                if (sendsEmail)
                {
                    Expect(delivery.Status == EmailDeliveryStatus.Sent &&
                           app.EmailInbox.Messages.Single().TextBody.Contains(configuredOrigin + link.Value), "Email did not use the configured origin.");
                }
                else
                {
                    Expect(delivery.Status == EmailDeliveryStatus.Failed && delivery.FailureCode == "MISSING_PUBLIC_URL" &&
                           app.EmailInbox.Messages.Count == 0, "Unusable origin must record a failure and skip email.");
                    using var recipient = app.Client();
                    var form = await recipient.GetStringAsync("/Account/ResetPassword");
                    var newPassword = "Manual!" + Guid.NewGuid().ToString("N") + "Aa1";
                    app.AdditionalSecrets.Add(newPassword);
                    using var reset = await recipient.PostAsync("/Account/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
                    {
                        ["__RequestVerificationToken"] = Token(form), ["UserId"] = Uri.UnescapeDataString(link.Groups[1].Value),
                        ["Token"] = Uri.UnescapeDataString(link.Groups[2].Value), ["Password"] = newPassword, ["ConfirmPassword"] = newPassword
                    }));
                    Expect(reset.IsSuccessStatusCode && AuthCookie(await Login(recipient, "handoff@example.invalid", newPassword)),
                        "Manual handoff did not allow password reset and sign-in.");
                }
            }, "Production", SecuritySuite.TrustedConnection);
        }
        return await Complete("email-notification-offline");
    }

    private sealed class PausedSender : IEmailSender
    {
        public string ProviderName => "Test";
        public int Calls;
        public readonly TaskCompletionSource Started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public readonly TaskCompletionSource Resume = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken ct)
        {
            if (Interlocked.Increment(ref Calls) == 1)
            {
                Started.TrySetResult();
                await Resume.Task.WaitAsync(ct);
            }
            return EmailSendResult.Sent(ProviderName);
        }
    }

    private static TestApplication CreateSmtpApp(int smtpPort) => new()
    {
        UseRealEmailSender = true,
        ExtraServices = services => services.Configure<EmailOptions>(o =>
        {
            o.Provider = "Smtp";
            o.FromEmail = "noreply@sims.edu.vn";
            o.FromName = "Cổng thông tin SIMS";
            o.CooldownSeconds = 0;
            o.MaxResendsPerHour = 10;
            o.Smtp.Host = "127.0.0.1";
            o.Smtp.Username = "";
            o.Smtp.Password = "";
            o.Smtp.Port = smtpPort;
            o.Smtp.UseStartTls = false;
            o.Smtp.TimeoutSeconds = 5;
        })
    };

    private static string HiddenInput(string html, string id)
        => Regex.Match(html, $"<input[^>]*id=\"{Regex.Escape(id)}\"[^>]*value=\"([^\"]*)\"").Groups[1].Value;

    private static string DecodeMimePart(string rawMime, string mediaType)
    {
        var sb = new StringBuilder();
        foreach (Match m in Regex.Matches(rawMime, @"(?<headers>(?:(?:Content-Type|Content-Transfer-Encoding|MIME-Version):[^\r\n]*\r?\n)+)\r?\n(?<body>[A-Za-z0-9+/=\r\n]+)", RegexOptions.IgnoreCase))
        {
            var headers = m.Groups["headers"].Value;
            if (!headers.Contains(mediaType, StringComparison.OrdinalIgnoreCase) ||
                !headers.Contains("base64", StringComparison.OrdinalIgnoreCase))
                continue;

            var b64 = Regex.Replace(m.Groups["body"].Value, @"\s+", "");
            if (b64.Length == 0) continue;
            try
            {
                sb.AppendLine(Encoding.UTF8.GetString(Convert.FromBase64String(b64)));
            }
            catch (FormatException)
            {
            }
        }
        return sb.ToString();
    }

    private static string DecodeAllParts(string rawMime)
        => WebUtility.HtmlDecode(DecodeMimePart(rawMime, "text/plain") + "\n" + DecodeMimePart(rawMime, "text/html"));

    private sealed record CapturedSmtpMessage(IReadOnlyList<string> Recipients, string RawData);

    private sealed class RejectDeliveryHistoryWrite : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (eventData.Context!.ChangeTracker.Entries<EmailDeliveryLog>().Any(e => e.State == EntityState.Added))
                throw new DbUpdateException("Simulated delivery history write failure.");
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }

    private sealed class LoopbackSmtpServer : IAsyncDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource _cts = new();
        private readonly ConcurrentQueue<CapturedSmtpMessage> _captured = new();
        private Task? _acceptLoop;

        public int Port { get; private set; }
        public bool RejectRcpt { get; set; }
        public IReadOnlyList<CapturedSmtpMessage> Captured => _captured.ToArray();

        public void Start()
        {
            _listener.Start();
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            _acceptLoop = Task.Run(AcceptLoopAsync);
        }

        private async Task AcceptLoopAsync()
        {
            while (!_cts.IsCancellationRequested)
            {
                try
                {
                    var client = await _listener.AcceptTcpClientAsync(_cts.Token);
                    _ = Task.Run(() => HandleClientAsync(client), _cts.Token);
                }
                catch (OperationCanceledException) { break; }
                catch (SocketException) { break; }
            }
        }

        private async Task HandleClientAsync(TcpClient client)
        {
            using var _ = client;
            await using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
            await using var writer = new StreamWriter(stream, Encoding.ASCII, leaveOpen: true) { NewLine = "\r\n", AutoFlush = true };

            await writer.WriteLineAsync("220 localhost SIMS Test SMTP Ready");
            var recipients = new List<string>();
            while (!_cts.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(_cts.Token);
                if (line == null) break;

                if (line.StartsWith("EHLO", StringComparison.OrdinalIgnoreCase) || line.StartsWith("HELO", StringComparison.OrdinalIgnoreCase))
                {
                    await writer.WriteLineAsync("250-localhost");
                    await writer.WriteLineAsync("250 SIZE 10485760");
                }
                else if (line.StartsWith("MAIL FROM:", StringComparison.OrdinalIgnoreCase))
                {
                    recipients.Clear();
                    await writer.WriteLineAsync("250 2.1.0 Ok");
                }
                else if (line.StartsWith("RCPT TO:", StringComparison.OrdinalIgnoreCase))
                {
                    if (RejectRcpt)
                    {
                        await writer.WriteLineAsync("550 5.1.1 Mailbox unavailable");
                        continue;
                    }
                    var addr = line["RCPT TO:".Length..].Trim().Trim('<', '>');
                    recipients.Add(addr);
                    await writer.WriteLineAsync("250 2.1.5 Ok");
                }
                else if (line.Equals("DATA", StringComparison.OrdinalIgnoreCase))
                {
                    await writer.WriteLineAsync("354 End data with <CR><LF>.<CR><LF>");
                    var body = new StringBuilder();
                    while (true)
                    {
                        var dataLine = await reader.ReadLineAsync(_cts.Token);
                        if (dataLine == null || dataLine == ".") break;
                        body.AppendLine(dataLine.StartsWith("..") ? dataLine[1..] : dataLine);
                    }
                    _captured.Enqueue(new CapturedSmtpMessage(recipients.ToArray(), body.ToString()));
                    await writer.WriteLineAsync("250 2.0.0 Queued");
                }
                else if (line.Equals("RSET", StringComparison.OrdinalIgnoreCase))
                {
                    recipients.Clear();
                    await writer.WriteLineAsync("250 2.0.0 Ok");
                }
                else if (line.Equals("QUIT", StringComparison.OrdinalIgnoreCase))
                {
                    await writer.WriteLineAsync("221 2.0.0 Bye");
                    break;
                }
                else
                {
                    await writer.WriteLineAsync("250 Ok");
                }
            }
        }

        public async ValueTask DisposeAsync()
        {
            _cts.Cancel();
            _listener.Stop();
            if (_acceptLoop != null)
            {
                try { await _acceptLoop; }
                catch (OperationCanceledException) { }
            }
            _cts.Dispose();
        }
    }
}
