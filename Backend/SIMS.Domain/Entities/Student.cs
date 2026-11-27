using SIMS.Domain.Common;

namespace SIMS.Domain.Entities;

public class Student : BaseEntity
{
    public string? UserId { get; set; }

    // Business code; the primary key is Id inherited from BaseEntity.
    public required string StudentId { get; set; }

    public DateTime DateOfBirth { get; set; }

    public required string Address { get; set; }

    public DateTime EnrollmentDate { get; set; }

    public Guid DepartmentId { get; set; }

    public Department? Department { get; set; }

    public ICollection<Enrollment> Enrollments { get; } = new List<Enrollment>();

    public ICollection<AcademicRecord> AcademicRecords { get; } = new List<AcademicRecord>();
}
