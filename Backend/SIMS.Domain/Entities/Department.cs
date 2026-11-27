using SIMS.Domain.Common;

namespace SIMS.Domain.Entities;

public class Department : BaseEntity
{
    public required string Code { get; set; }

    public required string Name { get; set; }

    public required string Description { get; set; }

    public ICollection<Student> Students { get; } = new List<Student>();

    public ICollection<Faculty> Faculties { get; } = new List<Faculty>();

    public ICollection<Course> Courses { get; } = new List<Course>();
}
