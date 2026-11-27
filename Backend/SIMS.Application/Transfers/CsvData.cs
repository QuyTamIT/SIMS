using System.Text;
using SIMS.Application.Common;

namespace SIMS.Application.Transfers;

public sealed record TransferRow(int Number, IReadOnlyList<string> Values, IReadOnlyList<string> Errors);
public sealed record TransferPreview(string Kind, IReadOnlyList<string> Headers, IReadOnlyList<TransferRow> Rows)
{
    public bool Valid => Rows.Count > 0 && Rows.All(r => r.Errors.Count == 0);
}
public interface IAcademicTransfers
{
    Task<TransferTable> ExportTableAsync(string actor,string kind,TransferFilter filter,CancellationToken ct=default);
    Task<TransferPreview> PreviewAsync(string actor, string kind, byte[] bytes, CancellationToken ct = default);
    Task<TransferPreview> ImportAsync(string actor, string kind, byte[] bytes, CancellationToken ct = default);
    Task<byte[]> ExportAsync(string actor, string kind, CancellationToken ct = default);
}
public static class AcademicCsv
{
    // Internal normalization only. Never serve this unneutralized CSV as a download.
    public static byte[] ForImport(TransferTable table)
    {
        var rows=new[]{table.Headers}.Concat(table.Rows);
        var bytes=Encoding.UTF8.GetBytes(string.Join("\r\n",rows.Select(r=>string.Join(',',r.Select(v=>"\""+v.Replace("\"","\"\"")+"\""))))+"\r\n");
        if(bytes.Length>MaxBytes)throw new ManagementInputException("Dữ liệu sau chuyển đổi vượt giới hạn 512 KiB của pipeline import.");return bytes;
    }
    public const int MaxBytes = 512 * 1024, MaxRows = 500;
    public static string[] Headers(string kind) => kind switch
    {
        "Students" => ["Code", "DateOfBirth", "Address", "EnrollmentDate", "DepartmentId", "UserId"],
        "Faculties" => ["Code", "Title", "HireDate", "DepartmentId", "UserId"],
        "Grades" => ["EnrollmentId", "Grade", "ExpectedUpdatedAt"],
        _ => throw new ManagementInputException("Loại dữ liệu không hợp lệ.")
    };
    public static IReadOnlyList<string[]> Parse(byte[] bytes, string kind)
    {
        if (bytes.Length is 0 or > MaxBytes) throw new ManagementInputException("CSV phải có dữ liệu, tối đa 512 KiB.");
        string text; try { text = new UTF8Encoding(false, true).GetString(bytes).TrimStart('\uFEFF'); } catch (DecoderFallbackException) { throw new ManagementInputException("CSV phải là UTF-8 hợp lệ."); }
        if (text.Contains('\0')) throw new ManagementInputException("CSV chứa ký tự không hợp lệ.");
        var rows = new List<string[]>(); var row = new List<string>(); var cell = new StringBuilder(); var quoted = false; var closed = false;
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (quoted) { if (ch == '"') { if (i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; } else { quoted = false; closed = true; } } else cell.Append(ch); }
            else if (ch == ',' || ch == '\r' || ch == '\n')
            {
                row.Add(cell.ToString()); cell.Clear(); closed = false;
                if (ch != ',') { if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++; rows.Add(row.ToArray()); row.Clear(); if (rows.Count > MaxRows + 1) throw new ManagementInputException("CSV tối đa 500 dòng dữ liệu."); }
            }
            else if (ch == '"' && cell.Length == 0 && !closed) quoted = true;
            else { if (closed || ch == '"') throw new ManagementInputException("Cấu trúc dấu nháy CSV không hợp lệ."); cell.Append(ch); }
            if (cell.Length > 8192 || row.Count > 16) throw new ManagementInputException("Trường CSV hoặc số cột vượt giới hạn.");
        }
        if (quoted) throw new ManagementInputException("CSV thiếu dấu nháy đóng.");
        if (cell.Length > 0 || row.Count > 0 || closed) { row.Add(cell.ToString()); rows.Add(row.ToArray()); }
        var expected = Headers(kind); if (rows.Count < 2 || rows.Count > MaxRows + 1 || !rows[0].SequenceEqual(expected)) throw new ManagementInputException("CSV phải có đúng header theo file mẫu và từ 1–500 dòng.");
        return rows.Skip(1).ToArray();
    }
    public static byte[] Write(IEnumerable<IEnumerable<string>> rows)
    {
        static string Cell(string value) { var trimmed = value.TrimStart(); if (trimmed.Length > 0 && "=+-@".Contains(trimmed[0]) || value.StartsWith('\t') || value.StartsWith('\r') || value.StartsWith('\n')) value = "'" + value; return "\"" + value.Replace("\"", "\"\"") + "\""; }
        return new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(string.Join("\r\n", rows.Select(r => string.Join(",", r.Select(Cell)))) + "\r\n")).ToArray();
    }
}
