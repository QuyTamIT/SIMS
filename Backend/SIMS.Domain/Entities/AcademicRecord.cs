using SIMS.Domain.Common;

namespace SIMS.Domain.Entities;

public class AcademicRecord : BaseEntity
{
    public Guid StudentId { get; set; }

    public Guid SemesterId { get; set; }

    public double GPA { get; set; }

    public double CPA { get; set; }

    public required string AcademicStatus { get; set; }

    public Student? Student { get; set; }

    public Semester? Semester { get; set; }
}
