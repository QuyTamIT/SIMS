using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Configurations;

public sealed class FacultyConfiguration : IEntityTypeConfiguration<Faculty>
{
    public void Configure(EntityTypeBuilder<Faculty> builder)
    {
        builder.ConfigureBaseProperties("Faculties");
        builder.Property(entity => entity.UpdatedAt).IsConcurrencyToken();

        builder.Property(entity => entity.UserId)
            .HasColumnName("UserId")
            .HasColumnType("nvarchar(450)")
            .HasMaxLength(450)
            .IsRequired(false);

        builder.Property(entity => entity.FacultyId)
            .HasColumnName("FacultyId")
            .HasColumnType("nvarchar(max)")
            .IsRequired(true);

        builder.Property(entity => entity.Title)
            .HasColumnName("Title")
            .HasColumnType("nvarchar(max)")
            .IsRequired(true);

        builder.Property(entity => entity.HireDate)
            .HasColumnName("HireDate")
            .HasColumnType("datetime2")
            .IsRequired(true);

        builder.Property(entity => entity.DepartmentId)
            .HasColumnName("DepartmentId")
            .HasColumnType("uniqueidentifier")
            .IsRequired(true);

        builder.HasOne(entity => entity.Department)
            .WithMany(entity => entity.Faculties)
            .HasForeignKey(entity => entity.DepartmentId)
            .IsRequired(true)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Faculties_Departments_DepartmentId");

        builder.HasIndex(entity => entity.DepartmentId)
            .HasDatabaseName("IX_Faculties_DepartmentId")
            .IsUnique(false);

        builder.HasIndex(entity => entity.UserId)
            .HasDatabaseName("IX_Faculties_UserId")
            .IsUnique(false);
    }
}
