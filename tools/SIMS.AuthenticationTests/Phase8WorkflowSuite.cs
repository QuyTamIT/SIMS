using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Application.Academics;
using SIMS.Application.Workflows;
using SIMS.Domain.Entities;
using SIMS.Persistence;
using static SIMS.AuthenticationTests.AuthenticationSuite;

namespace SIMS.AuthenticationTests;

internal static class Phase8WorkflowSuite
{
    private static async Task<AcademicResult> Act(TestApplication app,Func<IAcademicWorkflowService,Task<AcademicResult>> action){using var scope=app.Services.CreateScope();return await action(scope.ServiceProvider.GetRequiredService<IAcademicWorkflowService>());}
    internal static async Task Run()
    {
        await Check("Student registration ignores forged student ID, detects duplicate, preserves restore ID",async app=>{
            using var client=await AcademicManagementSuite.Admin(app);Guid course,term,id;
            using(var scope=app.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();course=db.Courses.Single(c=>c.Code=="FOREIGN").Id;term=db.Semesters.Single(s=>s.Name.StartsWith("Active")).Id;}
            var actor=new WorkflowActor(app.Store.User.Id,"Student");var result=await Act(app,s=>s.RegisterAsync(actor,app.Data.OtherStudentId,course,term));Expect(result.Outcome==AcademicOutcome.Saved,"Student registration failed.");id=result.Id!.Value;
            Expect((await Act(app,s=>s.RegisterAsync(actor,null,course,term))).Outcome==AcademicOutcome.Invalid,"Duplicate accepted.");
            DateTime? stamp;using(var scope=app.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();var row=db.Enrollments.AsNoTracking().Single(e=>e.Id==id);Expect(row.StudentId==app.Data.StudentId,"Forged StudentId accepted.");stamp=row.UpdatedAt;}
            Expect((await Act(app,s=>s.CancelAsync(actor,id,stamp))).Outcome==AcademicOutcome.Saved,"Cancel failed.");
            var restored=await Act(app,s=>s.RegisterAsync(actor,null,course,term));Expect(restored.Outcome==AcademicOutcome.Saved&&restored.Id==id,"Re-enroll created a new ID.");
            using(var scope=app.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();Expect(db.AuditLogs.Count(a=>a.EntityId==id.ToString())==3&&db.AcademicRecords.Count()==2,"Audit/history preservation failed.");}
        });
        foreach(var scenario in new[]{"pass","low","same-term","overlap","deleted-result","closed-target"})
            await Check("Prerequisite eligibility: "+scenario,async app=>{
                using var client=await AcademicManagementSuite.Admin(app);Guid course,term;
                using(var scope=app.Services.CreateScope()){
                    var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();var active=db.Semesters.Single(s=>s.Name.StartsWith("Active"));active.EndDate=new(2026,6,30);var past=db.Semesters.Single(s=>s.Name.StartsWith("Past"));past.EndDate=new(2025,6,30);
                    var previous=db.Enrollments.Single(e=>e.StudentId==app.Data.StudentId&&e.SemesterId==past.Id);previous.Grade=scenario=="low"?4.99:5;previous.IsDeleted=scenario=="deleted-result";
                    if(scenario=="same-term")previous.SemesterId=active.Id;if(scenario=="overlap")past.EndDate=active.StartDate;if(scenario=="closed-target")active.IsActive=false;
                    var next=new Course{Id=Guid.NewGuid(),Code="NEXT",Title="Next synthetic",Description="Test",Credits=3,DepartmentId=db.Departments.First().Id,PrerequisiteCourseId=previous.CourseId};db.Courses.Add(next);db.SaveChanges();course=next.Id;term=active.Id;
                }
                var result=await Act(app,s=>s.RegisterAsync(new(app.Store.User.Id,"Student"),null,course,term));
                Expect((result.Outcome==AcademicOutcome.Saved)==(scenario=="pass"),"Prerequisite/semester boundary incorrect.");
            });
        foreach(var scenario in new[]{"too-low","too-high","precision","null","foreign","old-term","stale","cancelled","disabled-policy","department"})
            await Check("Grade boundary denied: "+scenario,async app=>{
                using var client=await AcademicManagementSuite.Admin(app);Guid id;double? before;DateTime? stamp;decimal? grade=scenario switch{"too-low"=>-.01m,"too-high"=>10.01m,"precision"=>5.251m,"null"=>null,_=>5m};
                using(var scope=app.Services.CreateScope()){
                    var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();var row=db.Enrollments.Include(e=>e.Course).Include(e=>e.Semester).First(e=>scenario=="foreign"?e.Course!.Code=="FOREIGN":scenario=="old-term"?!e.Semester!.IsActive:e.StudentId==app.Data.StudentId&&!e.Grade.HasValue);
                    if(scenario=="cancelled"){row.IsDeleted=true;db.SaveChanges();}id=row.Id;before=row.Grade;stamp=scenario=="stale"?DateTime.UtcNow:row.UpdatedAt;
                    if(scenario=="department"){db.Departments.First().IsDeleted=true;db.SaveChanges();}
                    if(scenario=="disabled-policy")scope.ServiceProvider.GetRequiredService<GradePolicy>().AllowWrites=false;
                }
                Expect((await Act(app,s=>s.GradeAsync(new(app.Store.User.Id,scenario=="department"?"Administrator":"Faculty"),id,grade,stamp))).Outcome!=AcademicOutcome.Saved,"Invalid grade/ownership accepted.");
                using(var scope=app.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();Expect(db.Enrollments.AsNoTracking().Single(e=>e.Id==id).Grade==before&&!db.AuditLogs.Any(),"Rejected grade wrote data.");}
            });
        await Check("Own data scope excludes other student, foreign Faculty course and historical terms",async app=>{
            using var client=await AcademicManagementSuite.Admin(app);using var scope=app.Services.CreateScope();var service=scope.ServiceProvider.GetRequiredService<IAcademicWorkflowService>();
            var own=await service.ListAsync(new(app.Store.User.Id,"Student"),new());Expect(own.Page.Rows.All(e=>e.StudentId==app.Data.StudentId),"Foreign student leaked.");
            var faculty=await service.ListAsync(new(app.Store.User.Id,"Faculty"),new());Expect(faculty.Page.Rows.All(e=>e.CourseCode!="FOREIGN"&&e.SemesterActive&&!e.IsDeleted),"Foreign/historical faculty data leaked.");
            var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();var foreign=db.Enrollments.First(e=>e.StudentId==app.Data.OtherStudentId).Id;
            Expect(await service.DetailsAsync(new(app.Store.User.Id,"Student"),foreign)==null,"IDOR read exposed foreign enrollment.");
            Expect((await service.CancelAsync(new(app.Store.User.Id,"Student"),foreign,null)).Outcome==AcademicOutcome.Missing,"IDOR cancel accepted.");
        });
        foreach(var role in new[]{"Student","Faculty"})await Check("Phase8 direct URL authorization: "+role,async app=>{
            using var client=await AcademicPortalSuite.Portal(app,role);foreach(var path in new[]{"/Admin/Enrollments","/Admin/Grades","/Admin/Accounts","/Admin/Transfers","/Admin/Transfers/Export?kind=Students"})Expect((await client.GetAsync(path)).StatusCode==HttpStatusCode.Forbidden,"Admin route exposed: "+path);
            var foreign=role=="Student"?"/Faculty/Grades":"/Student/Enrollments";Expect((await client.GetAsync(foreign)).StatusCode==HttpStatusCode.Forbidden,"Other portal exposed.");
        });
        await Check("Phase8 all mutation surfaces reject absent CSRF",async app=>{
            using var client=await AcademicManagementSuite.Admin(app);using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();var id=db.Enrollments.First().Id;
            foreach(var path in new[]{"/Admin/Enrollments/Create",$"/Admin/Enrollments/{id}/Cancel",$"/Admin/Grades/{id}/Edit","/Student/Registration",$"/Student/Enrollments/{id}/Cancel",$"/Faculty/Grades/{id}/Edit","/Admin/Accounts/Create","/Admin/Accounts/x/Link","/Admin/Accounts/x/State","/Admin/Accounts/x/Setup","/Admin/Transfers/Preview","/Admin/Transfers/Confirm","/Account/SetPassword"})Expect((await client.PostAsync(path,new FormUrlEncodedContent(new Dictionary<string,string>()))).StatusCode==HttpStatusCode.BadRequest,"CSRF missing: "+path);
        });
    }
}
