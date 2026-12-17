using System.Globalization;

namespace SIMS.Application.Semesters;

public static class SemesterNaming
{
    public static IReadOnlyList<string> Seasons { get; } =
        Array.AsReadOnly(new[] { "Spring", "Summer", "Fall", "Winter" });

    public static string? CreateName(string? season, int year)
    {
        if (year is < 1900 or > 9999) return null;
        var canonical = Seasons.FirstOrDefault(value =>
            string.Equals(value, season?.Trim(), StringComparison.OrdinalIgnoreCase));
        return canonical is null ? null : $"{canonical} {year.ToString(CultureInfo.InvariantCulture)}";
    }
}

public sealed record SemesterNamingRow(Guid Id, string Name, DateTime StartDate, DateTime EndDate, bool IsActive);
public enum SemesterRenameResult { Saved, Missing, Conflict, Duplicate, Invalid }

public interface ISemesterNamingStore
{
    Task<IReadOnlyList<SemesterNamingRow>> ListAsync(CancellationToken ct);
    Task<SemesterRenameResult> RenameAsync(Guid id, string expectedName, string season, int year, CancellationToken ct);
}
