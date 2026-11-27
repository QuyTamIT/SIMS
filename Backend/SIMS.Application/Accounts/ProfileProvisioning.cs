using SIMS.Application.Academics;
using SIMS.Application.Students;
using SIMS.Application.Faculties;

namespace SIMS.Application.Accounts;

public sealed record ProfileProvisionResult(AcademicResult Result,string? AccountId=null);
public sealed class ProfileProvisionException(AcademicResult result):Exception("Account provisioning failed; the enclosing transaction must roll back.")
{
    public AcademicResult Result{get;}=result;
}
public interface IProfileProvisioning
{
    Task<ProfileProvisionResult> StudentAsync(string actor,CreateStudentCommand profile,AccountCreate account,CancellationToken ct=default);
    Task<ProfileProvisionResult> FacultyAsync(string actor,CreateFacultyCommand profile,AccountCreate account,CancellationToken ct=default);
}
public sealed class ProfileProvisioning(IStudentManagementService students,IFacultyManagementService faculties,IAccountManagement accounts,IAcademicTransactions transactions,SIMS.Application.Workflows.IWorkflowStore access):IProfileProvisioning
{
    private static ProfileProvisionResult Invalid()=>new(new(AcademicOutcome.Invalid,Errors:new Dictionary<string,string>{{"UserId","Chọn liên kết tài khoản có sẵn hoặc tạo tài khoản mới; không dùng đồng thời."}}));
    public async Task<ProfileProvisionResult> StudentAsync(string actor,CreateStudentCommand profile,AccountCreate account,CancellationToken ct=default)
    {
        if(!string.IsNullOrWhiteSpace(profile.Data.UserId))return Invalid();await using var tx=await transactions.BeginAsync(ct);
        if(!await access.AuthorizedAsync(new(actor,"Administrator"),ct))return new(new(AcademicOutcome.Missing));
        var result=await students.CreateAsync(profile,ct);if(result.Outcome!=StudentOutcome.Saved)return new(new(AcademicOutcome.Invalid,Errors:result.Errors));
        var created=await accounts.CreateAsync(actor,account with{Role="Student",ProfileId=result.Id},ct);
        if(created.Result.Outcome!=AcademicOutcome.Saved)throw new ProfileProvisionException(created.Result);
        await tx.CommitAsync(ct);return new(new(AcademicOutcome.Saved,result.Id),created.UserId);
    }
    public async Task<ProfileProvisionResult> FacultyAsync(string actor,CreateFacultyCommand profile,AccountCreate account,CancellationToken ct=default)
    {
        if(!string.IsNullOrWhiteSpace(profile.Data.UserId))return Invalid();await using var tx=await transactions.BeginAsync(ct);
        if(!await access.AuthorizedAsync(new(actor,"Administrator"),ct))return new(new(AcademicOutcome.Missing));
        var result=await faculties.CreateAsync(profile,ct);if(result.Outcome!=FacultyOutcome.Saved)return new(new(AcademicOutcome.Invalid,Errors:result.Errors));
        var created=await accounts.CreateAsync(actor,account with{Role="Faculty",ProfileId=result.Id},ct);
        if(created.Result.Outcome!=AcademicOutcome.Saved)throw new ProfileProvisionException(created.Result);
        await tx.CommitAsync(ct);return new(new(AcademicOutcome.Saved,result.Id),created.UserId);
    }
}
