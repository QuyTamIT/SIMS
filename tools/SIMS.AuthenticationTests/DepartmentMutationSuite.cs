using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Persistence;
using static SIMS.AuthenticationTests.AuthenticationSuite;
using static SIMS.AuthenticationTests.AcademicManagementSuite;
using static SIMS.AuthenticationTests.StudentMutationSuite;

namespace SIMS.AuthenticationTests;

internal static class DepartmentMutationSuite
{
    internal static async Task Run()
    {
        await Check("Department create edit archive restore retain relationships", async app =>
        {
            using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var academics = AcademicSnapshot(db); var fields = Fields(); fields["IsDeleted"] = "true"; fields["Id"] = Guid.NewGuid().ToString();
            Expect((await Post(client, "/Admin/Departments/Create", fields)).StatusCode == HttpStatusCode.Redirect, "Create Department failed.");
            var row = db.Departments.AsNoTracking().Single(d => d.Code == "NEW-DEPT");
            fields = Fields(); fields["Name"] = "Updated department"; fields["Code"] = "FORGED";
            Expect((await Post(client, $"/Admin/Departments/{row.Id}/Edit", fields)).StatusCode == HttpStatusCode.Redirect, "Edit Department failed.");
            Expect(db.Departments.AsNoTracking().Single(d => d.Id == row.Id).Code == "NEW-DEPT", "Department code changed.");
            Expect((await Post(client, $"/Admin/Departments/{row.Id}/Delete", new())).StatusCode == HttpStatusCode.Redirect, "Delete Department failed.");
            Expect(db.Departments.AsNoTracking().Single(d => d.Id == row.Id).IsDeleted, "Department physically deleted or unchanged.");
            Expect((await Post(client, $"/Admin/Departments/{row.Id}/Restore", new())).StatusCode == HttpStatusCode.Redirect && AcademicSnapshot(db) == academics, "Restore changed academics.");
        });
        await Check("Department relations gate and CSRF protect writes", async app =>
        {
            using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); var id = db.Departments.First().Id;
            Expect((await Post(client, $"/Admin/Departments/{id}/Delete", new())).StatusCode == HttpStatusCode.Conflict && !db.Departments.AsNoTracking().Single(d => d.Id == id).IsDeleted, "Referenced Department deleted.");
            Expect((await client.PostAsync("/Admin/Departments/Create", new FormUrlEncodedContent(Fields()))).StatusCode == HttpStatusCode.BadRequest, "Department CSRF accepted.");
        });
        await Check("Department duplicate deleted invalid and stale requests do not save", async app =>
        {
            using var client = await Admin(app); using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await Post(client, "/Admin/Departments/Create", Fields()); var row = db.Departments.AsNoTracking().Single(d => d.Code == "NEW-DEPT");
            await Post(client, $"/Admin/Departments/{row.Id}/Delete", new()); var count = db.Departments.Count();
            Expect((await Post(client, "/Admin/Departments/Create", Fields())).StatusCode == HttpStatusCode.OK && db.Departments.Count() == count, "Deleted code reused.");
            var fields = Fields(); fields["Code"] = "OTHER"; fields["Name"] = " "; await Post(client, "/Admin/Departments/Create", fields);
            Expect(db.Departments.Count() == count, "Invalid department saved.");
            await Post(client, $"/Admin/Departments/{row.Id}/Restore", new()); fields = Fields(); fields["ExpectedUpdatedAt"] = "";
            Expect((await Post(client, $"/Admin/Departments/{row.Id}/Edit", fields)).StatusCode == HttpStatusCode.Conflict, "Stale Department overwrote current value.");
        });
    }
    internal static Dictionary<string, string> Fields() => new() { ["Code"] = " NEW-DEPT ", ["Name"] = "New department", ["Description"] = "Synthetic" };
}
