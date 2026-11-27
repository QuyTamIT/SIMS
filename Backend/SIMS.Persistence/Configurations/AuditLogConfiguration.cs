using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Configurations;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ConfigureBaseProperties("AuditLogs");

        builder.Property(entity => entity.UserId)
            .HasColumnName("UserId")
            .HasColumnType("nvarchar(max)")
            .IsRequired(true);

        builder.Property(entity => entity.Action)
            .HasColumnName("Action")
            .HasColumnType("nvarchar(max)")
            .IsRequired(true);

        builder.Property(entity => entity.EntityName)
            .HasColumnName("EntityName")
            .HasColumnType("nvarchar(max)")
            .IsRequired(true);

        builder.Property(entity => entity.EntityId)
            .HasColumnName("EntityId")
            .HasColumnType("nvarchar(max)")
            .IsRequired(true);

        builder.Property(entity => entity.Changes)
            .HasColumnName("Changes")
            .HasColumnType("nvarchar(max)")
            .IsRequired(true);
    }
}
