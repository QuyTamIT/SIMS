using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Configurations;

public sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.ConfigureBaseProperties("Departments");
        builder.Property(entity => entity.UpdatedAt).IsConcurrencyToken();

        builder.Property(entity => entity.Code)
            .HasColumnName("Code")
            .HasColumnType("nvarchar(max)")
            .IsRequired(true);

        builder.Property(entity => entity.Name)
            .HasColumnName("Name")
            .HasColumnType("nvarchar(max)")
            .IsRequired(true);

        builder.Property(entity => entity.Description)
            .HasColumnName("Description")
            .HasColumnType("nvarchar(max)")
            .IsRequired(true);
    }
}
