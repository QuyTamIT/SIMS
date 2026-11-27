using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Configurations;

public sealed class SemesterConfiguration : IEntityTypeConfiguration<Semester>
{
    public void Configure(EntityTypeBuilder<Semester> builder)
    {
        builder.ConfigureBaseProperties("Semesters");

        builder.Property(entity => entity.Name)
            .HasColumnName("Name")
            .HasColumnType("nvarchar(max)")
            .IsRequired(true);

        builder.Property(entity => entity.StartDate)
            .HasColumnName("StartDate")
            .HasColumnType("datetime2")
            .IsRequired(true);

        builder.Property(entity => entity.EndDate)
            .HasColumnName("EndDate")
            .HasColumnType("datetime2")
            .IsRequired(true);

        builder.Property(entity => entity.IsActive)
            .HasColumnName("IsActive")
            .HasColumnType("bit")
            .IsRequired(true);
    }
}
