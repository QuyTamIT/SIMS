using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using SIMS.Persistence;
using SIMS.Application.Accounts;
using SIMS.Application.Academics;
using SIMS.Persistence.Identity;
using static SIMS.AuthenticationTests.AuthenticationSuite;

namespace SIMS.AuthenticationTests;

internal static class Phase8AccountSuite
{
    internal static async Task Run()
    {
        await Check("Real EF Identity account creation and one-time first password login/logout",async app=>{
            app.RealIdentity=true;app.Store.Roles.Clear();app.Store.Roles.Add("Administrator");
            using var client=app.Client();Expect(AuthCookie(await Login(client,app.Store.User.Email!,app.Store.Password)),"Real Identity fixture login failed.");
            Expect((await client.GetAsync("/Admin/Accounts")).StatusCode==HttpStatusCode.OK,"Account list failed.");
            string id;PasswordSetup setup;
            using(var scope=app.Services.CreateScope()){
                var service=scope.ServiceProvider.GetRequiredService<IAccountManagement>();var result=await service.CreateAsync(app.Store.User.Id,new("phase8@example.invalid","Test","Only","Student",null));
                Expect(result.Result.Outcome==AcademicOutcome.Saved,"Account creation failed.");id=result.UserId!;
            }
            using(var scope=app.Services.CreateScope()){
                var service=scope.ServiceProvider.GetRequiredService<IAccountManagement>();var row=(await service.DetailsAsync(app.Store.User.Id,id))!;
                Expect(!row.HasPassword&&row.Roles.SequenceEqual(new[]{"Student"}),"Unsafe initial password/roles.");setup=(await service.IssueSetupAsync(app.Store.User.Id,id,row.Version))!;Expect(setup!=null,"Setup not issued.");
            }
            var password=Guid.NewGuid().ToString("N")+"!aA1";
            app.AdditionalSecrets.Add(password);app.AdditionalSecrets.Add(setup!.Token);
            using(var recipient=app.Client()){
                var form=await recipient.GetStringAsync("/Account/SetPassword");var response=await recipient.PostAsync("/Account/SetPassword",new FormUrlEncodedContent(new Dictionary<string,string>{{"__RequestVerificationToken",Token(form)},{"UserId",id},{"Token",setup!.Token},{"Password",password},{"ConfirmPassword",password}}));
                var responseHtml=await response.Content.ReadAsStringAsync();Expect(response.StatusCode==HttpStatusCode.OK&&WebUtility.HtmlDecode(responseHtml).Contains("Đã thiết lập mật khẩu")&&!responseHtml.Contains(password),"First password HTTP failed/reflected secret.");
            }
            using(var scope=app.Services.CreateScope())Expect(!await scope.ServiceProvider.GetRequiredService<IAccountManagement>().SetFirstPasswordAsync(id,setup!.Token,password+"x"),"Setup replay/reset accepted.");
            using var student=app.Client();Expect(AuthCookie(await Login(student,"phase8@example.invalid",password)),"Created account cannot log in via Identity.");
            var html=await student.GetStringAsync("/Student/Dashboard");Expect((await student.PostAsync("/Account/Logout",new FormUrlEncodedContent(new Dictionary<string,string>{{"__RequestVerificationToken",Token(html)}}))).StatusCode==HttpStatusCode.Redirect,"Logout failed.");
            using(var scope=app.Services.CreateScope()){
                var service=scope.ServiceProvider.GetRequiredService<IAccountManagement>();var row=(await service.DetailsAsync(app.Store.User.Id,id))!;
                Expect(await service.IssueSetupAsync(app.Store.User.Id,id,row.Version)==null,"Existing password reset link issued.");
                Expect((await service.SetActiveAsync(app.Store.User.Id,id,false,row.Version)).Outcome==AcademicOutcome.Saved,"Disable failed.");
            }
            Expect(!AuthCookie(await Login(student,"phase8@example.invalid",password)),"Inactive account logged in.");
        });
        await Check("Account role/link/duplicate/admin protections",async app=>{
            app.RealIdentity=true;app.Store.Roles.Clear();app.Store.Roles.Add("Administrator");using var client=app.Client();
            using var scope=app.Services.CreateScope();var service=scope.ServiceProvider.GetRequiredService<IAccountManagement>();
            Expect((await service.CreateAsync(app.Store.User.Id,new("admin-attempt@example.invalid","Test","Only","Administrator",null))).Result.Outcome==AcademicOutcome.Invalid,"Administrator role provisioning accepted.");
            Expect((await service.CreateAsync(app.Store.User.Id,new(app.Store.User.Email!,"Test","Only","Student",null))).Result.Outcome==AcademicOutcome.Invalid,"Duplicate email accepted.");
            var admin=(await service.DetailsAsync(app.Store.User.Id,app.Store.User.Id))!;Expect((await service.SetActiveAsync(app.Store.User.Id,admin.Id,false,admin.Version)).Outcome==AcademicOutcome.Invalid,"Self admin disabled.");
            var result=await service.CreateAsync(app.Store.User.Id,new("link-test@example.invalid","Test","Only","Student",null));var account=(await service.DetailsAsync(app.Store.User.Id,result.UserId!))!;
            Expect((await service.LinkAsync(app.Store.User.Id,account.Id,new("Student",app.Data.OtherStudentId,account.Version))).Outcome==AcademicOutcome.Invalid,"Stole existing linked profile.");
            Expect((await service.LinkAsync(app.Store.User.Id,account.Id,new("Student",app.Data.StudentId,"stale"))).Outcome==AcademicOutcome.Conflict,"Stale account update accepted.");
            Expect(await service.IssueSetupAsync(app.Store.User.Id,admin.Id,admin.Version)==null,"Seed/existing password reset accepted.");
        });
        await Check("New setup invalidates prior link and rejects weak passwords",async app=>{
            app.RealIdentity=true;app.Store.Roles.Clear();app.Store.Roles.Add("Administrator");using var client=app.Client();string id;PasswordSetup first,second;
            using(var scope=app.Services.CreateScope()){var s=scope.ServiceProvider.GetRequiredService<IAccountManagement>();id=(await s.CreateAsync(app.Store.User.Id,new("tokens@example.invalid","Test","Only","Faculty",null))).UserId!;first=(await s.IssueSetupAsync(app.Store.User.Id,id,(await s.DetailsAsync(app.Store.User.Id,id))!.Version))!;}
            using(var scope=app.Services.CreateScope()){var s=scope.ServiceProvider.GetRequiredService<IAccountManagement>();second=(await s.IssueSetupAsync(app.Store.User.Id,id,(await s.DetailsAsync(app.Store.User.Id,id))!.Version))!;}
            using(var scope=app.Services.CreateScope()){var s=scope.ServiceProvider.GetRequiredService<IAccountManagement>();Expect(!await s.SetFirstPasswordAsync(id,first.Token,Guid.NewGuid()+"!aA1")&&!await s.SetFirstPasswordAsync(id,second.Token,"weak"),"Old token or weak password accepted.");}
        });
        await Check("Account creates linked Student and grants Faculty through unlinked profile only",async app=>{
            app.RealIdentity=true;app.Store.Roles.Clear();app.Store.Roles.Add("Administrator");using var client=app.Client();string id;
            using(var scope=app.Services.CreateScope()){
                var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();db.Students.Single(s=>s.Id==app.Data.OtherStudentId).UserId=null;db.Faculties.Single(f=>f.Id==app.Data.OtherFacultyId).UserId=null;db.SaveChanges();
                var service=scope.ServiceProvider.GetRequiredService<IAccountManagement>();var created=await service.CreateAsync(app.Store.User.Id,new("dual@example.invalid","Test","Only","Student",app.Data.OtherStudentId));Expect(created.Result.Outcome==AcademicOutcome.Saved,"Profile/account create failed.");id=created.UserId!;
            }
            using(var scope=app.Services.CreateScope()){
                var service=scope.ServiceProvider.GetRequiredService<IAccountManagement>();var row=(await service.DetailsAsync(app.Store.User.Id,id))!;Expect((await service.LinkAsync(app.Store.User.Id,id,new("Faculty",app.Data.OtherFacultyId,row.Version))).Outcome==AcademicOutcome.Saved,"Safe additional-role link failed.");
            }
            using(var scope=app.Services.CreateScope()){
                var service=scope.ServiceProvider.GetRequiredService<IAccountManagement>();var row=(await service.DetailsAsync(app.Store.User.Id,id))!;var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();Expect(row.Roles.Count==2&&row.Profiles.Count==2&&!row.HasPassword&&db.Enrollments.Count()==7&&db.AcademicRecords.Count()==2,"Link changed credentials/academics.");
            }
        });
    }
}
