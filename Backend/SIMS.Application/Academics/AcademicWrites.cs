namespace SIMS.Application.Academics;

public enum AcademicOutcome { Saved, Unchanged, Invalid, Missing, Conflict, Related }
public sealed record AcademicResult(AcademicOutcome Outcome, Guid? Id = null, IReadOnlyDictionary<string, string>? Errors = null);
public interface IAcademicTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct);
}
public interface IAcademicTransactions
{
    Task<IAcademicTransaction> BeginAsync(CancellationToken ct);
}
public static class AcademicValidation
{
    public static void Text(Dictionary<string, string> errors, string key, string? value, int max, string? old = null, bool required = true)
    {
        if (required && string.IsNullOrWhiteSpace(value)) errors[key] = "Vui lòng nhập thông tin bắt buộc.";
        else if (value != old && value?.Trim().Length > max) errors[key] = $"Thông tin mới hoặc thay đổi tối đa {max} ký tự.";
    }
    public static DateTime NextVersion(DateTime? previous)
    {
        var now = DateTime.UtcNow;
        return previous is { } old && now <= old ? old.AddTicks(1) : now;
    }
}
