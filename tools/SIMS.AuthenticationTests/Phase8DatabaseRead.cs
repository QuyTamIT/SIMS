using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SIMS.Application.Accounts;
using SIMS.Application.Transfers;
using SIMS.Application.Workflows;
using SIMS.DatabaseConnectionTest;
using SIMS.Persistence;

namespace SIMS.AuthenticationTests;

internal static class Phase8DatabaseRead
{
    internal static async Task<int> Run()
    {
        var guard=new ReadOnlyCommandGuard();object result;var success=false;var stage="configuration";
        try{
            var config=new ConfigurationBuilder().SetBasePath(Path.GetFullPath("Frontend/SIMS.Web")).AddJsonFile("appsettings.json").AddJsonFile("appsettings.Development.json").AddEnvironmentVariables().Build();
            var connection=new SqlConnectionStringBuilder(config.GetConnectionString("DefaultConnection"));
            if(!Environment.MachineName.Equals("QUYTAMMM",StringComparison.OrdinalIgnoreCase)||!connection.IntegratedSecurity||connection.DataSource!=@"QUYTAMMM\QUYTAM"||connection.InitialCatalog!="SIMSDb"||connection.UserID.Length!=0||connection.Password.Length!=0||connection.Encrypt==SqlConnectionEncryptOption.Optional)throw new InvalidOperationException("UnapprovedReadTarget");
            connection.ApplicationIntent=ApplicationIntent.ReadOnly;connection.ApplicationName="SIMS.Phase8ReadOnlyTest";connection.ConnectTimeout=10;
            var effective=new ConfigurationBuilder().AddConfiguration(config).AddInMemoryCollection(new Dictionary<string,string?>{{"ConnectionStrings:DefaultConnection",connection.ConnectionString}}).Build();
            var services=new ServiceCollection();services.AddLogging(l=>l.ClearProviders());services.AddPersistence(effective);ProbeServices.AddReadOnlySafety(services,guard);
            using var provider=services.BuildServiceProvider(new ServiceProviderOptions{ValidateScopes=true,ValidateOnBuild=true});await using var scope=provider.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            stage="target";var target=await db.Database.SqlQueryRaw<DashboardTarget>("SELECT CONVERT(nvarchar(128), SERVERPROPERTY('MachineName')) AS [Machine], CONVERT(nvarchar(128), SERVERPROPERTY('InstanceName')) AS [Instance], CONVERT(nvarchar(128), DB_NAME()) AS [Database]").SingleAsync();
            if(target.Machine!="QUYTAMMM"||target.Instance!="QUYTAM"||target.Database!="SIMSDb")throw new InvalidOperationException("ObservedReadTargetMismatch");
            var service=scope.ServiceProvider.GetRequiredService<IAcademicWorkflowService>();
            var roleUsers=await(from ur in db.UserRoles.AsNoTracking() join role in db.Roles.AsNoTracking() on ur.RoleId equals role.Id join user in db.Users.AsNoTracking() on ur.UserId equals user.Id where user.IsActive select new{user.Id,Role=role.Name}).ToListAsync();
            var admin=roleUsers.First(u=>u.Role=="Administrator").Id;var actor=new WorkflowActor(admin,"Administrator");var facultyCount=0;var studentCount=0;
            stage="admin-workflows";var all=await service.ListAsync(actor,new(Status:"all",PageSize:50));
            foreach(var row in all.Page.Rows){await service.DetailsAsync(actor,row.Id);await service.HistoryAsync(actor,row.Id);await service.ListAsync(actor,new(Search:row.StudentCode,CourseId:row.CourseId,SemesterId:row.SemesterId));}
            foreach(var kind in new[]{"students","courses","semesters"})await service.ReferencesAsync(actor,kind,null);
            stage="faculty-workflows";foreach(var user in roleUsers.Where(u=>u.Role=="Faculty")){var page=await service.ListAsync(new(user.Id,"Faculty"),new());facultyCount+=page.Page.Total;foreach(var row in page.Page.Rows)await service.DetailsAsync(new(user.Id,"Faculty"),row.Id);}
            stage="student-workflows";foreach(var user in roleUsers.Where(u=>u.Role=="Student")){var page=await service.ListAsync(new(user.Id,"Student"),new());studentCount+=page.Page.Total;await service.EligibleAsync(user.Id,null,null);}
            stage="accounts";var accounts=scope.ServiceProvider.GetRequiredService<IAccountManagement>();var users=await accounts.ListAsync(admin,new());foreach(var row in users.Rows)await accounts.DetailsAsync(admin,row.Id);
            await accounts.ListAsync(admin,new(Role:"Student",Status:"active",Linked:"yes"));await accounts.ProfilesAsync(admin,"Student",null);await accounts.ProfilesAsync(admin,"Faculty",null);
            stage="export";var transfers=scope.ServiceProvider.GetRequiredService<IAcademicTransfers>();foreach(var kind in new[]{"Students","Faculties","Grades"})await transfers.ExportAsync(admin,kind);
            var tracked=db.ChangeTracker.Entries().Count();success=guard.AllowedReads>0&&guard.BlockedCommands==0&&tracked==0;
            result=new{Status=success?"PASS":"FAIL",Mode="phase8-database-read",TargetVerified=true,EnrollmentRows=all.Page.Total,FacultyScopedRows=facultyCount,StudentScopedRows=studentCount,Accounts=users.Total,ReadCommands=guard.AllowedReads,BlockedCommands=guard.BlockedCommands,TrackedEntities=tracked,WritesTested=false,AuthenticationTested=false,ObservedUtc=DateTimeOffset.UtcNow};
        }catch(Exception error){result=new{Status="FAIL",Mode="phase8-database-read",Stage=stage,FailureType=error.GetType().Name,SqlNumber=error is SqlException sql?(int?)sql.Number:null,TranslationFailure=error.Message.Contains("could not be translated",StringComparison.OrdinalIgnoreCase),ReadCommands=guard.AllowedReads,BlockedCommands=guard.BlockedCommands};}
        var json=JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true});await File.WriteAllTextAsync("tools/SIMS.AuthenticationTests/obj/latest-phase8-database-read-result.json",json);Console.WriteLine(json);return success?0:1;
    }
}
