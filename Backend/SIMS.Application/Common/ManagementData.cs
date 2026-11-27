namespace SIMS.Application.Common;

public sealed record PageResult<T>(IReadOnlyList<T> Rows, int Total, int Number, int Size)
{
    public int Pages => Math.Max(1, (int)Math.Ceiling(Total / (double)Size));
}
public sealed record DepartmentOption(Guid Id, string Name, bool IsDeleted);
public sealed record IdentityAccountOption(string Id, string Name, string? Email);
public sealed class ManagementInputException(string message) : Exception(message);
