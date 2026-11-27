using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIMS.Domain.Common;

namespace SIMS.Persistence.Configurations;

internal static class EntityConfiguration
{
    internal static void ConfigureBaseProperties<T>(this EntityTypeBuilder<T> builder, string tableName)
        where T : BaseEntity
    {
        builder.HasBaseType((Type?)null);
        builder.ToTable(tableName);
        builder.HasKey(entity => entity.Id).HasName($"PK_{tableName}");

        builder.Property(entity => entity.Id).HasColumnName("Id")
            .HasColumnType("uniqueidentifier").ValueGeneratedNever();
        builder.Property(entity => entity.CreatedAt).HasColumnName("CreatedAt")
            .HasColumnType("datetime2").IsRequired();
        builder.Property(entity => entity.UpdatedAt).HasColumnName("UpdatedAt")
            .HasColumnType("datetime2").IsRequired(false);
        builder.Property(entity => entity.IsDeleted).HasColumnName("IsDeleted")
            .HasColumnType("bit").IsRequired();
    }
}
