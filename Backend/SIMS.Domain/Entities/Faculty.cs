using SIMS.Domain.Common;

namespace SIMS.Domain.Entities;

public class Faculty : BaseEntity
{
    public string? UserId { get; set; }

    // Business code; the primary key is Id inherited from BaseEntity.
    public required string FacultyId { get; set; }

    public required string Title { get; set; }

    public DateTime HireDate { get; set; }

    public Guid DepartmentId { get; set; }

    public Department? Department { get; set; }

    public ICollection<Course> AssignedCourses { get; } = new List<Course>();
}
