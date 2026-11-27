using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Configurations;

public sealed class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ConfigureBaseProperties("Students");
        // Application-managed token on an existing datetime2 column; no schema change.
        builder.Property(entity => entity.UpdatedAt).IsConcurrencyToken();

        builder.Property(entity => entity.UserId)
            .HasColumnName("UserId")
            .HasColumnType("nvarchar(450)")
            .HasMaxLength(450)
            .IsRequired(false);

        builder.Property(entity => entity.StudentId)
            .HasColumnName("StudentId")
            .HasColumnType("nvarchar(max)")
            .IsRequired(true);

        builder.Property(entity => entity.DateOfBirth)
            .HasColumnName("DateOfBirth")
            .HasColumnType("datetime2")
            .IsRequired(true);

        builder.Property(entity => entity.Address)
            .HasColumnName("Address")
            .HasColumnType("nvarchar(max)")
            .IsRequired(true);

        builder.Property(entity => entity.EnrollmentDate)
            .HasColumnName("EnrollmentDate")
            .HasColumnType("datetime2")
            .IsRequired(true);

        builder.Property(entity => entity.DepartmentId)
            .HasColumnName("DepartmentId")
            .HasColumnType("uniqueidentifier")
            .IsRequired(true);

        builder.HasOne(entity => entity.Department)
            .WithMany(entity => entity.Students)
            .HasForeignKey(entity => entity.DepartmentId)
            .IsRequired(true)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Students_Departments_DepartmentId");

        builder.HasIndex(entity => entity.DepartmentId)
            .HasDatabaseName("IX_Students_DepartmentId")
            .IsUnique(false);

        builder.HasIndex(entity => entity.UserId)
            .HasDatabaseName("IX_Students_UserId")
            .IsUnique(false);
    }
}
