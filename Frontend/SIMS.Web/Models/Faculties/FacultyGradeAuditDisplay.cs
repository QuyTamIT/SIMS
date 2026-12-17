using System.Globalization;
using System.Text.Json;
using SIMS.Application.Workflows;

namespace SIMS.Web.Models.Faculties;

/// <summary>
/// Presentation data for a single enrollment audit log item on the faculty grade edit screen.
/// </summary>
public sealed record FacultyGradeAuditItem(
    string ActionLabel,
    string Summary,
    string TimestampText,
    bool IsNeutral,
    string Tone);

/// <summary>
/// Formats stored enrollment <see cref="AuditEntry"/> payloads into readable Vietnamese messages
/// without altering persisted audit records or inventing missing values.
/// </summary>
public static class FacultyGradeAuditDisplay
{
    private readonly record struct ParsedGrade(bool IsValid, bool HasValue, decimal? DecimalValue, double? DoubleValue, string? Formatted);

    public static FacultyGradeAuditItem Format(AuditEntry? entry)
    {
        if (entry is null)
        {
            return NeutralItem("Không rõ thời gian", "Cập nhật dữ liệu",
                "Đã ghi nhận thay đổi trên hồ sơ đăng ký (dữ liệu không hợp lệ).");
        }

        var timestamp = FormatTimestamp(entry.At);
        var action = entry.Action?.Trim() ?? string.Empty;

        if (action.Equals("Enroll", StringComparison.OrdinalIgnoreCase))
            return new("Đăng ký môn", "Đã đăng ký môn học", timestamp, false, "primary");

        if (action.Equals("ReEnroll", StringComparison.OrdinalIgnoreCase))
            return new("Đăng ký lại", "Đã đăng ký lại môn học", timestamp, false, "primary");

        if (action.Equals("CancelEnrollment", StringComparison.OrdinalIgnoreCase))
            return new("Hủy đăng ký", "Đã hủy đăng ký môn học", timestamp, false, "danger");

        if (action.Equals("SetGrade", StringComparison.OrdinalIgnoreCase))
            return FormatSetGrade(entry.Changes, timestamp);

        return NeutralItem(timestamp, "Cập nhật dữ liệu",
            "Đã ghi nhận thay đổi trên hồ sơ đăng ký (loại sự kiện chưa hỗ trợ hiển thị chi tiết).");
    }

    public static string FormatTimestamp(DateTime at)
    {
        if (at == default) return "Không rõ thời gian";
        var utc = at.Kind == DateTimeKind.Local ? at.ToUniversalTime() : at;
        return utc.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture) + " UTC";
    }

    private static FacultyGradeAuditItem FormatSetGrade(string? changesJson, string timestamp)
    {
        if (!TryReadBeforeAfterGrades(changesJson, out var before, out var after))
        {
            return NeutralItem(timestamp, "Cập nhật điểm",
                "Đã ghi nhận cập nhật điểm (dữ liệu chi tiết cũ, thiếu hoặc không hợp lệ).");
        }

        if (!before.HasValue && after.HasValue)
            return new("Nhập điểm", $"Đã nhập điểm: Chưa có điểm → {after.Formatted}", timestamp, false, "primary");

        if (before.HasValue && after.HasValue)
        {
            if (GradesEqual(before, after))
                return new("Cập nhật điểm", $"Đã cập nhật điểm: {before.Formatted} → {after.Formatted}", timestamp, false, "primary");

            return new("Sửa điểm", $"Đã sửa điểm: {before.Formatted} → {after.Formatted}", timestamp, false, "warning");
        }

        if (before.HasValue && !after.HasValue)
            return new("Sửa điểm", $"Đã sửa điểm: {before.Formatted} → Chưa có điểm", timestamp, false, "warning");

        return NeutralItem(timestamp, "Cập nhật điểm",
            "Đã ghi nhận cập nhật điểm (trước và sau đều chưa có điểm).");
    }

    private static FacultyGradeAuditItem NeutralItem(string timestamp, string actionLabel, string summary) =>
        new(actionLabel, summary, timestamp, true, "neutral");

    private static bool TryReadBeforeAfterGrades(string? changesJson, out ParsedGrade before, out ParsedGrade after)
    {
        before = default;
        after = default;
        if (string.IsNullOrWhiteSpace(changesJson)) return false;

        try
        {
            using var doc = JsonDocument.Parse(changesJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return false;
            if (!TryGetPropertyCaseInsensitive(doc.RootElement, "Before", out var beforeElement) ||
                !TryGetPropertyCaseInsensitive(doc.RootElement, "After", out var afterElement))
            {
                return false;
            }

            if (beforeElement.ValueKind != JsonValueKind.Object || afterElement.ValueKind != JsonValueKind.Object)
                return false;

            if (!TryGetPropertyCaseInsensitive(beforeElement, "Grade", out var beforeGradeElement) ||
                !TryGetPropertyCaseInsensitive(afterElement, "Grade", out var afterGradeElement))
            {
                return false;
            }

            before = ParseGrade(beforeGradeElement);
            after = ParseGrade(afterGradeElement);
            return before.IsValid && after.IsValid;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static ParsedGrade ParseGrade(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Null)
            return new(true, false, null, null, null);

        if (element.ValueKind == JsonValueKind.Number)
        {
            if (element.TryGetDecimal(out var dec))
                return new(true, true, dec, null, dec.ToString("0.############################", CultureInfo.InvariantCulture));

            if (element.TryGetDouble(out var dbl) && double.IsFinite(dbl))
                return new(true, true, null, dbl, dbl.ToString("G15", CultureInfo.InvariantCulture));

            return default;
        }

        if (element.ValueKind == JsonValueKind.String)
        {
            var raw = element.GetString()?.Trim();
            if (!string.IsNullOrEmpty(raw) &&
                decimal.TryParse(raw, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var parsed))
            {
                return new(true, true, parsed, null, parsed.ToString("0.############################", CultureInfo.InvariantCulture));
            }
        }

        return default;
    }

    private static bool GradesEqual(ParsedGrade a, ParsedGrade b)
    {
        if (a.DecimalValue.HasValue && b.DecimalValue.HasValue)
            return a.DecimalValue.Value == b.DecimalValue.Value;

        if (a.DoubleValue.HasValue && b.DoubleValue.HasValue)
            return a.DoubleValue.Value.Equals(b.DoubleValue.Value);

        return string.Equals(a.Formatted, b.Formatted, StringComparison.Ordinal);
    }

    private static bool TryGetPropertyCaseInsensitive(JsonElement obj, string name, out JsonElement value)
    {
        if (obj.TryGetProperty(name, out value)) return true;

        foreach (var prop in obj.EnumerateObject())
        {
            if (prop.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                value = prop.Value;
                return true;
            }
        }

        value = default;
        return false;
    }
}
