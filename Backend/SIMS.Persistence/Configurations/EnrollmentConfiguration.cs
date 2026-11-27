using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Configurations;

public sealed class EnrollmentConfiguration : IEntityTypeConfiguration<Enrollment>
{
    public void Configure(EntityTypeBuilder<Enrollment> builder)
    {
        builder.ConfigureBaseProperties("Enrollments");
        builder.Property(entity=>entity.UpdatedAt).IsConcurrencyToken();
        builder.Property(entity=>entity.Grade).IsConcurrencyToken();

        builder.Property(entity => entity.StudentId)
            .HasColumnName("StudentId")
            .HasColumnType("uniqueidentifier")
            .IsRequired(true);

        builder.Property(entity => entity.CourseId)
            .HasColumnName("CourseId")
            .HasColumnType("uniqueidentifier")
            .IsRequired(true);

        builder.Property(entity => entity.SemesterId)
            .HasColumnName("SemesterId")
            .HasColumnType("uniqueidentifier")
            .IsRequired(true);

        builder.Property(entity => entity.EnrollmentDate)
            .HasColumnName("EnrollmentDate")
            .HasColumnType("datetime2")
            .IsRequired(true);

        builder.Property(entity => entity.Grade)
            .HasColumnName("Grade")
            .HasColumnType("float")
            .IsRequired(false);

        builder.HasOne(entity => entity.Course)
            .WithMany(entity => entity.Enrollments)
            .HasForeignKey(entity => entity.CourseId)
            .IsRequired(true)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Enrollments_Courses_CourseId");

        builder.HasOne(entity => entity.Semester)
            .WithMany(entity => entity.Enrollments)
            .HasForeignKey(entity => entity.SemesterId)
            .IsRequired(true)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Enrollments_Semesters_SemesterId");

        builder.HasOne(entity => entity.Student)
            .WithMany(entity => entity.Enrollments)
            .HasForeignKey(entity => entity.StudentId)
            .IsRequired(true)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Enrollments_Students_StudentId");

        builder.HasIndex(entity => entity.CourseId)
            .HasDatabaseName("IX_Enrollments_CourseId")
            .IsUnique(false);

        builder.HasIndex(entity => entity.SemesterId)
            .HasDatabaseName("IX_Enrollments_SemesterId")
            .IsUnique(false);

        builder.HasIndex(entity => entity.StudentId)
            .HasDatabaseName("IX_Enrollments_StudentId")
            .IsUnique(false);
    }
}
