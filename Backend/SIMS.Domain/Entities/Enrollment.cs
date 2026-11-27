using SIMS.Domain.Common;

namespace SIMS.Domain.Entities;

public class Enrollment : BaseEntity
{
    public Guid StudentId { get; set; }

    public Guid CourseId { get; set; }

    public Guid SemesterId { get; set; }

    public DateTime EnrollmentDate { get; set; }

    public double? Grade { get; set; }

    public Student? Student { get; set; }

    public Course? Course { get; set; }

    public Semester? Semester { get; set; }
}
