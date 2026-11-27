using SIMS.Domain.Common;

namespace SIMS.Domain.Entities;

public class Semester : BaseEntity
{
    public required string Name { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public bool IsActive { get; set; }

    public ICollection<Enrollment> Enrollments { get; } = new List<Enrollment>();

    public ICollection<AcademicRecord> AcademicRecords { get; } = new List<AcademicRecord>();
}
