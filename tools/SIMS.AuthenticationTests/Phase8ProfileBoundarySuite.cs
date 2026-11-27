using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Domain.Entities;
using SIMS.Persistence;
using SIMS.Persistence.Identity;
using static SIMS.AuthenticationTests.AuthenticationSuite;

namespace SIMS.AuthenticationTests;

internal static class Phase8ProfileBoundarySuite
{
    internal static async Task Run()
    {
        foreach(var edit in new[]{false,true})foreach(var faculty in new[]{false,true})foreach(var conflict in new[]{"code","link"})
            await Check($"Account/profile integration rechecks competing {conflict}, Faculty={faculty}, Edit={edit}",async app=>{
                using var client=await AcademicManagementSuite.Admin(app);using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();var department=db.Departments.First().Id;var candidate="new-link-fixture";
                db.Users.Add(new AppUser{Id=candidate,FirstName="Synthetic",LastName="Link",IsActive=true});db.UserRoles.Add(new IdentityUserRole<string>{UserId=candidate,RoleId="fixture-"+(faculty?"Faculty":"Student")});db.SaveChanges();
                var target=Guid.NewGuid();if(edit){if(faculty)db.Faculties.Add(new Faculty{Id=target,FacultyId="BOUNDARY-NEW",DepartmentId=department,Title="Synthetic"});else db.Students.Add(new Student{Id=target,StudentId="BOUNDARY-NEW",DepartmentId=department,Address="Synthetic"});db.SaveChanges();}
                app.FacultyTransactions.BeforeBegin=_=>{app.FacultyTransactions.BeforeBegin=null;using var other=app.Services.CreateScope();var writer=other.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    if(faculty)writer.Faculties.Add(new Faculty{Id=Guid.NewGuid(),FacultyId=conflict=="code"?"BOUNDARY-NEW":"COMPETING",UserId=conflict=="link"?candidate:null,DepartmentId=department,Title="Synthetic"});
                    else writer.Students.Add(new Student{Id=Guid.NewGuid(),StudentId=conflict=="code"?"BOUNDARY-NEW":"COMPETING",UserId=conflict=="link"?candidate:null,DepartmentId=department,Address="Synthetic"});writer.SaveChanges();};
                var fields=faculty?FacultyMutationSuite.Fields(db):StudentMutationSuite.Fields(db);fields["Code"]="BOUNDARY-NEW";fields["UserId"]=candidate;
                var response=await StudentMutationSuite.Post(client,"/Admin/"+(faculty?"Faculties":"Students")+(edit?"/"+target+"/Edit":"/Create"),fields);
                Expect(response.StatusCode==(edit?HttpStatusCode.Conflict:HttpStatusCode.BadRequest),"Write-boundary conflict was not rejected.");
                Expect((faculty?db.Faculties.AsNoTracking().Count(p=>p.UserId==candidate):db.Students.AsNoTracking().Count(p=>p.UserId==candidate))<=1,"Identity profile link duplicated.");
            });
    }
}
