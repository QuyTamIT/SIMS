using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Transfers;
using SIMS.Persistence.Identity;
using SIMS.Web.Models;
using SIMS.Web.Models.Workflows;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator"), AutoValidateAntiforgeryToken, Route("Admin/Transfers")]
public sealed class AdminTransfersController(IAcademicTransfers transfers, TransferPreviewStore previews, UserManager<AppUser> users, ILogger<AdminTransfersController> logger,SIMS.Application.Workflows.IAcademicWorkflowService workflows,SIMS.Application.Students.IStudentManagementService students) : AdminManagementControllerBase(users, logger, ManagementSection.Imports)
{
    [HttpGet("")] public Task<IActionResult> Index(CancellationToken ct) => Render(async()=>{var data=await workflows.ListAsync(new(CurrentUserId,"Administrator"),new(Status:"all"),ct);return View(new TransferExportOptions(await students.GetDepartmentsAsync(ct),data.Courses,data.Semesters));});
    [HttpGet("Template")] public Task<IActionResult> Template(string kind,string format="csv") => Render(()=>{
        var headers=AcademicCsv.Headers(kind);if(format=="xlsx")return Task.FromResult<IActionResult>(File(AcademicWorkbook.Write(new TransferTable(headers,[])),AcademicWorkbook.ContentType,kind+"-template.xlsx"));
        if(format!="csv")return Task.FromResult<IActionResult>(BadRequest());return Task.FromResult<IActionResult>(File(Encoding.UTF8.GetBytes(string.Join(',',headers)+"\r\n"),"text/csv; charset=utf-8",kind+"-template.csv"));
    });
    [HttpGet("Export")] public Task<IActionResult> Export(string kind,[FromQuery] TransferFilter filter,string? format,CancellationToken ct) => Render(async()=>{
        if(!ModelState.IsValid||format is not(null or "csv" or "xlsx"))return BadRequest();var table=await transfers.ExportTableAsync(CurrentUserId,kind,filter,ct);
        return format=="xlsx"?File(AcademicWorkbook.Write(table),AcademicWorkbook.ContentType,kind+"-export.xlsx"):File(AcademicCsv.Write(new[]{table.Headers}.Concat(table.Rows)),"text/csv; charset=utf-8",kind+"-export.csv");
    });
    [HttpPost("Preview"), RequestSizeLimit(2200 * 1024), RequestFormLimits(MultipartBodyLengthLimit = 2200 * 1024)]
    public Task<IActionResult> Preview(string kind, IFormFile? file, CancellationToken ct) => Render(async () =>
    {
        AcademicCsv.Headers(kind);
        if(file==null||file.Length<=0)return Notice(400,"File không hợp lệ","Chọn CSV hoặc XLSX theo file mẫu.");var extension=Path.GetExtension(file.FileName).ToLowerInvariant();
        if(extension is not(".csv" or ".xlsx")||file.Length>(extension==".xlsx"?AcademicWorkbook.MaxBytes:AcademicCsv.MaxBytes)||file.ContentType is not("text/csv" or "text/plain" or "application/vnd.ms-excel" or "application/octet-stream" or "application/zip" or AcademicWorkbook.ContentType))return Notice(400,"File không hợp lệ","CSV tối đa 512 KiB; XLSX tối đa 2 MiB; không nhận XLS/XLSM.");
        await using var stream=new MemoryStream();await file.CopyToAsync(stream,ct);var bytes=stream.ToArray();WorkbookImport? workbook=null;
        if(extension==".xlsx"){workbook=AcademicWorkbook.Read(bytes,kind);bytes=workbook.Csv;}
        var preview=await transfers.PreviewAsync(CurrentUserId,kind,bytes,ct);
        if(workbook!=null)preview=preview with{Rows=preview.Rows.Select((row,i)=>row with{Number=workbook.SourceRows[i],Errors=workbook.Errors.TryGetValue(workbook.SourceRows[i],out var error)?row.Errors.Append(error).ToArray():row.Errors}).ToArray()};
        return View("Preview",new TransferView(preview,preview.Valid?previews.Add(CurrentUserId,kind,bytes,workbook?.SourceRows):null));
    });
    [HttpPost("Confirm")]
    public Task<IActionResult> Confirm(string previewId, CancellationToken ct) => Render(async () =>
    {
        var upload = string.IsNullOrEmpty(previewId) ? null : previews.Claim(CurrentUserId, previewId); if (upload == null) return Notice(409, "Preview không khả dụng", "Preview đã hết hạn, đã dùng hoặc không thuộc tài khoản này. Tải lại CSV để kiểm tra.");
        var result=await transfers.ImportAsync(CurrentUserId,upload.Kind,upload.Bytes,ct);if(upload.SourceRows!=null)result=result with{Rows=result.Rows.Select((row,i)=>row with{Number=upload.SourceRows[i]}).ToArray()};return View("Preview",new TransferView(result,null,Imported:result.Valid));
    });
}
