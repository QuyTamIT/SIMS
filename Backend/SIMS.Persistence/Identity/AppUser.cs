using Microsoft.AspNetCore.Identity;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Identity;

public class AppUser : IdentityUser
{
    public required string FirstName { get; set; }

    public required string LastName { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public ICollection<Student> Students { get; } = new List<Student>();

    public ICollection<Faculty> Faculties { get; } = new List<Faculty>();
}
