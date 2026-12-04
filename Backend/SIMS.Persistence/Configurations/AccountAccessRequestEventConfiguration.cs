using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Configurations;

public sealed class AccountAccessRequestEventConfiguration : IEntityTypeConfiguration<AccountAccessRequestEvent>
{
    public void Configure(EntityTypeBuilder<AccountAccessRequestEvent> builder)
    {
        builder.ConfigureBaseProperties("AccountAccessRequestEvents");

        builder.Property(e => e.RequestId)
            .HasColumnName("RequestId")
            .HasColumnType("uniqueidentifier")
            .IsRequired();

        builder.Property(e => e.EventType)
            .HasColumnName("EventType")
            .HasColumnType("nvarchar(32)")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(e => e.ActorUserId)
            .HasColumnName("ActorUserId")
            .HasColumnType("nvarchar(450)")
            .HasMaxLength(450)
            .IsRequired(false);

        builder.Property(e => e.ActorDisplay)
            .HasColumnName("ActorDisplay")
            .HasColumnType("nvarchar(256)")
            .HasMaxLength(256)
            .IsRequired(false);

        builder.Property(e => e.Summary)
            .HasColumnName("Summary")
            .HasColumnType("nvarchar(256)")
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(e => e.Detail)
            .HasColumnName("Detail")
            .HasColumnType("nvarchar(1000)")
            .HasMaxLength(1000)
            .IsRequired(false);

        builder.Property(e => e.OccurredAt)
            .HasColumnName("OccurredAt")
            .HasColumnType("datetime2")
            .IsRequired();

        builder.HasOne(e => e.Request)
            .WithMany(r => r.Events)
            .HasForeignKey(e => e.RequestId)
            .HasConstraintName("FK_AccountAccessRequestEvents_AccountAccessRequests_RequestId")
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();

        builder.HasIndex(e => new { e.RequestId, e.OccurredAt })
            .HasDatabaseName("IX_AccountAccessRequestEvents_RequestId_OccurredAt");
    }
}
