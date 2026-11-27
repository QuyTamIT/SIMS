using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Configurations;

public sealed class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> builder)
    {
        builder.ConfigureBaseProperties("Courses");
        builder.Property(entity => entity.UpdatedAt).IsConcurrencyToken();

        builder.Property(entity => entity.Code)
            .HasColumnName("Code")
            .HasColumnType("nvarchar(max)")
            .IsRequired(true);

        builder.Property(entity => entity.Title)
            .HasColumnName("Title")
            .HasColumnType("nvarchar(max)")
            .IsRequired(true);

        builder.Property(entity => entity.Description)
            .HasColumnName("Description")
            .HasColumnType("nvarchar(max)")
            .IsRequired(true);

        builder.Property(entity => entity.Credits)
            .HasColumnName("Credits")
            .HasColumnType("int")
            .IsRequired(true);

        builder.Property(entity => entity.DepartmentId)
            .HasColumnName("DepartmentId")
            .HasColumnType("uniqueidentifier")
            .IsRequired(true);

        builder.Property(entity => entity.AssignedFacultyId)
            .HasColumnName("AssignedFacultyId")
            .HasColumnType("uniqueidentifier")
            .IsRequired(false);

        builder.Property(entity => entity.PrerequisiteCourseId)
            .HasColumnName("PrerequisiteCourseId")
            .HasColumnType("uniqueidentifier")
            .IsRequired(false);

        builder.HasOne(entity => entity.PrerequisiteCourse)
            .WithMany(entity => entity.DependentCourses)
            .HasForeignKey(entity => entity.PrerequisiteCourseId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Courses_Courses_PrerequisiteCourseId");

        builder.HasOne(entity => entity.Department)
            .WithMany(entity => entity.Courses)
            .HasForeignKey(entity => entity.DepartmentId)
            .IsRequired(true)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Courses_Departments_DepartmentId");

        builder.HasOne(entity => entity.AssignedFaculty)
            .WithMany(entity => entity.AssignedCourses)
            .HasForeignKey(entity => entity.AssignedFacultyId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Courses_Faculties_AssignedFacultyId");

        builder.HasIndex(entity => entity.AssignedFacultyId)
            .HasDatabaseName("IX_Courses_AssignedFacultyId")
            .IsUnique(false);

        builder.HasIndex(entity => entity.DepartmentId)
            .HasDatabaseName("IX_Courses_DepartmentId")
            .IsUnique(false);

        builder.HasIndex(entity => entity.PrerequisiteCourseId)
            .HasDatabaseName("IX_Courses_PrerequisiteCourseId")
            .IsUnique(false);
    }
}
