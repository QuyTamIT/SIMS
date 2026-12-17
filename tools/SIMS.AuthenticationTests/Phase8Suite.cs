using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Application.Workflows;
using SIMS.Application.Academics;
using SIMS.Persistence;
using static SIMS.AuthenticationTests.AuthenticationSuite;

namespace SIMS.AuthenticationTests;

internal static class Phase8Suite
{
    internal static async Task<int> Run()
    {
        await Check("Phase8 Admin enrollment and grade routes",async app=>{
            using var client=await AcademicManagementSuite.Admin(app);
            foreach(var path in new[]{"/Admin/Enrollments","/Admin/Grades"})Expect((await client.GetAsync(path)).StatusCode==HttpStatusCode.OK,"Phase8 Admin route missing.");
        });
        foreach(var role in new[]{"Student","Faculty"})
            await Check("Phase8 own workflow route: "+role,async app=>{
                using var client=await AcademicPortalSuite.Portal(app,role);
                var path=role=="Student"?"/Student/Enrollments":"/Faculty/Grades";
                Expect((await client.GetAsync(path)).StatusCode==HttpStatusCode.OK,"Phase8 portal missing.");
            });
        await Check("Phase8 unauthorized workflows challenge",async app=>{
            using var client=app.Client();foreach(var path in new[]{"/Admin/Enrollments","/Admin/Grades","/Student/Enrollments","/Faculty/Grades"})
                Expect((await client.GetAsync(path)).StatusCode==HttpStatusCode.Redirect,"Anonymous workflow not challenged.");
        });
        await Check("Phase8 full Razor forms render including optional scripts",async app=>{
            using var client=await AcademicManagementSuite.Admin(app);using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();var id=db.Enrollments.First(e=>!e.Grade.HasValue).Id;
            foreach(var path in new[]{"/Admin/Accounts/Create","/Admin/Accounts/"+app.Store.User.Id+"/Details","/Admin/Enrollments/Create","/Admin/Grades/"+id+"/Edit","/Faculty/Grades/"+id+"/Edit","/Student/Registration","/Student/Grades","/Account/SetPassword"})Expect((await client.GetAsync(path)).StatusCode==HttpStatusCode.OK,"Razor form failed: "+path);
        });
        await Check("Grade form retains invalid input and server context",async app=>{
            using var client=await AcademicManagementSuite.Admin(app);
            using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var id=db.Enrollments.First(e=>!e.Grade.HasValue).Id;
            var response=await StudentMutationSuite.Post(client,$"/Admin/Grades/{id}/Edit",new(){["Grade"]="oops"});
            Expect(response.StatusCode==HttpStatusCode.OK&&(await response.Content.ReadAsStringAsync()).Contains("name=\"Grade\""),"Invalid form lost context.");
        });
        await Check("Configurable grade policy boundaries without rounding",app=>{
            var policy=new GradePolicy{AllowWrites=true};policy.ValidateConfiguration();
            Expect(policy.Accepts(0m)&&policy.Accepts(10m)&&policy.Accepts(5.25m)&&!policy.Accepts(-.01m)&&!policy.Accepts(10.01m)&&!policy.Accepts(5.251m),"Grade policy boundary failed.");
            return Task.CompletedTask;
        });
        await Check("Workflow mutations preserve stored GPA and audit changes",async app=>{
            using var client=await AcademicManagementSuite.Admin(app);
            Guid id;using(var scope=app.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();id=db.Enrollments.First(e=>!e.Grade.HasValue).Id;}
            using(var scope=app.Services.CreateScope()){
                var service=scope.ServiceProvider.GetRequiredService<IAcademicWorkflowService>();var actor=new WorkflowActor(app.Store.User.Id,"Faculty");
                Expect((await service.GradeAsync(actor,id,8.25m,null)).Outcome==AcademicOutcome.Saved,"Valid grade rejected.");
            }
            using(var scope=app.Services.CreateScope()){
                var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();var row=db.Enrollments.AsNoTracking().Single(e=>e.Id==id);
                Expect(row.Grade==8.25&&db.AuditLogs.Count(a=>a.EntityId==id.ToString())==1&&db.AcademicRecords.Any(a=>a.GPA==2.75&&a.CPA==3.12),"Grade/audit/GPA preservation failed.");
                var service=scope.ServiceProvider.GetRequiredService<IAcademicWorkflowService>();
                Expect((await service.CancelAsync(new(app.Store.User.Id,"Student"),id,row.UpdatedAt)).Outcome==AcademicOutcome.Invalid,"Graded enrollment cancelled.");
            }
        });
        await Phase8AccountSuite.Run();
        await Phase8WorkflowSuite.Run();
        await FacultyGradeAuditSuite.Run();
        await Phase8ProfileBoundarySuite.Run();
        await Phase8TransferSuite.Run();
        await Check("CSV route exists",async app=>{using var client=await AcademicManagementSuite.Admin(app);Expect((await client.GetAsync("/Admin/Transfers")).StatusCode==HttpStatusCode.OK,"Missing CSV route.");});
        return await Complete("phase8-offline");
    }
}
