using SIMS.Domain.Common;

namespace SIMS.Domain.Entities;

public class Course : BaseEntity
{
    public required string Code { get; set; }

    public required string Title { get; set; }

    public required string Description { get; set; }

    public int Credits { get; set; }

    public Guid DepartmentId { get; set; }

    public Guid? AssignedFacultyId { get; set; }

    public Guid? PrerequisiteCourseId { get; set; }

    public Department? Department { get; set; }

    public Faculty? AssignedFaculty { get; set; }

    public Course? PrerequisiteCourse { get; set; }

    public ICollection<Course> DependentCourses { get; } = new List<Course>();

    public ICollection<Enrollment> Enrollments { get; } = new List<Enrollment>();
}
