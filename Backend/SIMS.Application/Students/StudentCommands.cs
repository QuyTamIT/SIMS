namespace SIMS.Application.Students;

public sealed record StudentWriteData(DateTime? DateOfBirth, string? Address, DateTime? EnrollmentDate, Guid? DepartmentId, string? UserId);
public sealed record CreateStudentCommand(string? Code, StudentWriteData Data);
public sealed record EditStudentCommand(StudentWriteData Data, DateTime? ExpectedUpdatedAt);
public enum StudentOutcome { Saved, Unchanged, Invalid, Missing, Conflict }
public sealed record StudentMutationResult(StudentOutcome Outcome, Guid? Id = null, IReadOnlyDictionary<string, string>? Errors = null);
