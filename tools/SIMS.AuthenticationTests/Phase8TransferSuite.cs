using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using System.Net;
using SIMS.Application.Transfers;
using SIMS.Persistence;
using SIMS.Web.Models.Workflows;
using static SIMS.AuthenticationTests.AuthenticationSuite;
namespace SIMS.AuthenticationTests;
internal static class Phase8TransferSuite
{
    internal static async Task Run()
    {
        await Check("CSV strict parsing and formula-safe export",app=>{
            var csv="Code,Title,HireDate,DepartmentId,UserId\r\nF1,\"Dr, A\",2020-01-01,00000000-0000-0000-0000-000000000001,\r\n";
            Expect(AcademicCsv.Parse(Encoding.UTF8.GetBytes(csv),"Faculties")[0][1]=="Dr, A","Quoted CSV parsing failed.");
            foreach(var text in new[]{csv.Replace("\"Dr, A\"","\"Dr, A\"oops"),csv.Replace("Code,Title","Title,Code"),csv.Replace("\"Dr, A\"","\"unterminated")}){
                var rejected=false;try{AcademicCsv.Parse(Encoding.UTF8.GetBytes(text),"Faculties");}catch(SIMS.Application.Common.ManagementInputException){rejected=true;}Expect(rejected,"Malformed CSV accepted.");
            }
            var encoded=Encoding.UTF8.GetString(AcademicCsv.Write(new[]{new[]{"=1+1","@cmd","normal"}}));Expect(encoded.Contains("'=1+1")&&encoded.Contains("'@cmd"),"CSV formula injection.");return Task.CompletedTask;
        });
        await Check("CSV preview rejects invalid rows without writes",async app=>{
            using var client=await AcademicManagementSuite.Admin(app);using var scope=app.Services.CreateScope();
            var service=scope.ServiceProvider.GetRequiredService<IAcademicTransfers>();var preview=await service.PreviewAsync(app.Store.User.Id,"Grades",Encoding.UTF8.GetBytes("EnrollmentId,Grade,ExpectedUpdatedAt\nnot-guid,99,\n"));
            Expect(!preview.Valid&&preview.Rows[0].Errors.Count>0,"Invalid grade preview accepted.");
        });
        await Check("CSV whole-file revalidation rejects mixed and duplicate rows before writing",async app=>{
            using var client=await AcademicManagementSuite.Admin(app);using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();var service=scope.ServiceProvider.GetRequiredService<IAcademicTransfers>();var department=db.Departments.First().Id;var before=db.Students.Count();
            var header="Code,DateOfBirth,Address,EnrollmentDate,DepartmentId,UserId\n";var row=$"CSV-STU,2000-01-01,Synthetic,2020-01-01,{department},\n";
            foreach(var csv in new[]{header+row+row,header+row+$"INVALID,9999-01-01,Synthetic,2020-01-01,{department},\n"}){var result=await service.ImportAsync(app.Store.User.Id,"Students",Encoding.UTF8.GetBytes(csv));Expect(!result.Valid&&db.Students.Count()==before,"Invalid batch partially wrote data.");}
            var valid=await service.ImportAsync(app.Store.User.Id,"Students",Encoding.UTF8.GetBytes(header+row));Expect(valid.Valid&&db.Students.Count()==before+1,"Valid Student CSV did not import.");
        });
        await Check("CSV Faculty and Grades successful imports preserve existing grades and GPA",async app=>{
            using var client=await AcademicManagementSuite.Admin(app);Guid id,department;
            using(var scope=app.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();id=db.Enrollments.First(e=>!e.Grade.HasValue).Id;department=db.Departments.First().Id;}
            using(var scope=app.Services.CreateScope()){var service=scope.ServiceProvider.GetRequiredService<IAcademicTransfers>();Expect((await service.ImportAsync(app.Store.User.Id,"Faculties",Encoding.UTF8.GetBytes($"Code,Title,HireDate,DepartmentId,UserId\nCSV-FAC,Doctor,2020-01-01,{department},\n"))).Valid,"Faculty CSV failed.");}
            using(var scope=app.Services.CreateScope()){var service=scope.ServiceProvider.GetRequiredService<IAcademicTransfers>();Expect((await service.ImportAsync(app.Store.User.Id,"Grades",Encoding.UTF8.GetBytes($"EnrollmentId,Grade,ExpectedUpdatedAt\n{id},6.25,\n"))).Valid,"Grade CSV failed.");}
            using(var scope=app.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();var row=db.Enrollments.AsNoTracking().Single(e=>e.Id==id);var service=scope.ServiceProvider.GetRequiredService<IAcademicTransfers>();Expect(!(await service.ImportAsync(app.Store.User.Id,"Grades",Encoding.UTF8.GetBytes($"EnrollmentId,Grade,ExpectedUpdatedAt\n{id},9,{row.UpdatedAt:O}\n"))).Valid,"CSV overwrote grade.");Expect(db.Enrollments.AsNoTracking().Single(e=>e.Id==id).Grade==6.25&&db.AcademicRecords.Any(a=>a.GPA==2.75&&a.CPA==3.12),"Grades/GPA changed unexpectedly.");}
        });
        await Check("CSV HTTP upload preview explicit confirmation and one-time replay guard",async app=>{
            using var client=await AcademicManagementSuite.Admin(app);Guid department;using(var scope=app.Services.CreateScope())department=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Departments.First().Id;
            var html=await client.GetStringAsync("/Admin/Transfers");using var body=new MultipartFormDataContent();body.Add(new StringContent(Token(html)),"__RequestVerificationToken");body.Add(new StringContent("Faculties"),"kind");var csv=new ByteArrayContent(Encoding.UTF8.GetBytes($"Code,Title,HireDate,DepartmentId,UserId\nHTTP-CSV,Doctor,2020-01-01,{department},\n"));csv.Headers.ContentType=new("text/csv");body.Add(csv,"file","synthetic.csv");
            var preview=await client.PostAsync("/Admin/Transfers/Preview",body);Expect(preview.StatusCode==HttpStatusCode.OK,"Upload preview failed.");var view=await preview.Content.ReadAsStringAsync();var id=StudentMutationSuite.Hidden(view,"previewId");Expect(id.Length==64,"No confirmation preview.");
            using(var scope=app.Services.CreateScope())Expect(!scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Faculties.Any(f=>f.FacultyId=="HTTP-CSV"),"Preview wrote data.");
            var fields=new Dictionary<string,string>{{"__RequestVerificationToken",Token(view)},{"previewId",id}};Expect((await client.PostAsync("/Admin/Transfers/Confirm",new FormUrlEncodedContent(fields))).StatusCode==HttpStatusCode.OK,"Confirm failed.");Expect((await client.PostAsync("/Admin/Transfers/Confirm",new FormUrlEncodedContent(fields))).StatusCode==HttpStatusCode.Conflict,"Replay accepted.");
            using(var scope=app.Services.CreateScope())Expect(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Faculties.Count(f=>f.FacultyId=="HTTP-CSV")==1,"Confirm wrote wrong count.");
        });
        await Check("Preview cache is owner-bound and consumed once",app=>{using var store=new TransferPreviewStore();var id=store.Add("owner","Students",new byte[]{1});Expect(store.Claim("other",id)==null&&store.Claim("owner",id)!=null&&store.Claim("owner",id)==null,"Preview ownership/replay failure.");return Task.CompletedTask;});
    }
}
