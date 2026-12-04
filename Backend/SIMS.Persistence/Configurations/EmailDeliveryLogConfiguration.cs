using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Configurations;

public sealed class EmailDeliveryLogConfiguration : IEntityTypeConfiguration<EmailDeliveryLog>
{
    public void Configure(EntityTypeBuilder<EmailDeliveryLog> builder)
    {
        builder.ConfigureBaseProperties("EmailDeliveries");

        builder.Property(e => e.NotificationKind)
            .HasColumnName("NotificationKind")
            .HasColumnType("int")
            .IsRequired();

        builder.Property(e => e.Status)
            .HasColumnName("Status")
            .HasColumnType("int")
            .IsRequired();

        builder.Property(e => e.RecipientEmail)
            .HasColumnName("RecipientEmail")
            .HasColumnType("nvarchar(254)")
            .HasMaxLength(254)
            .IsRequired();

        builder.Property(e => e.NormalizedRecipientEmail)
            .HasColumnName("NormalizedRecipientEmail")
            .HasColumnType("nvarchar(254)")
            .HasMaxLength(254)
            .IsRequired();

        builder.Property(e => e.Subject)
            .HasColumnName("Subject")
            .HasColumnType("nvarchar(256)")
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(e => e.Provider)
            .HasColumnName("Provider")
            .HasColumnType("nvarchar(64)")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(e => e.ExternalMessageId)
            .HasColumnName("ExternalMessageId")
            .HasColumnType("nvarchar(256)")
            .HasMaxLength(256)
            .IsRequired(false);

        builder.Property(e => e.FailureCode)
            .HasColumnName("FailureCode")
            .HasColumnType("nvarchar(64)")
            .HasMaxLength(64)
            .IsRequired(false);

        builder.Property(e => e.FailureReason)
            .HasColumnName("FailureReason")
            .HasColumnType("nvarchar(500)")
            .HasMaxLength(500)
            .IsRequired(false);

        builder.Property(e => e.TargetUserId)
            .HasColumnName("TargetUserId")
            .HasColumnType("nvarchar(450)")
            .HasMaxLength(450)
            .IsRequired(false);

        builder.Property(e => e.AccessRequestId)
            .HasColumnName("AccessRequestId")
            .HasColumnType("uniqueidentifier")
            .IsRequired(false);

        builder.Property(e => e.PasswordResetRequestId)
            .HasColumnName("PasswordResetRequestId")
            .HasColumnType("uniqueidentifier")
            .IsRequired(false);

        builder.Property(e => e.TriggeredByUserId)
            .HasColumnName("TriggeredByUserId")
            .HasColumnType("nvarchar(450)")
            .HasMaxLength(450)
            .IsRequired(false);

        builder.Property(e => e.TriggeredByDisplay)
            .HasColumnName("TriggeredByDisplay")
            .HasColumnType("nvarchar(256)")
            .HasMaxLength(256)
            .IsRequired(false);

        builder.Property(e => e.AttemptNumber)
            .HasColumnName("AttemptNumber")
            .HasColumnType("int")
            .IsRequired();

        builder.Property(e => e.IdempotencyKey)
            .HasColumnName("IdempotencyKey")
            .HasColumnType("nvarchar(128)")
            .HasMaxLength(128)
            .IsRequired(false);

        builder.Property(e => e.SentAt)
            .HasColumnName("SentAt")
            .HasColumnType("datetime2")
            .IsRequired(false);

        builder.HasIndex(e => new { e.AccessRequestId, e.CreatedAt })
            .HasDatabaseName("IX_EmailDeliveries_AccessRequestId_CreatedAt");

        builder.HasIndex(e => new { e.PasswordResetRequestId, e.CreatedAt })
            .HasDatabaseName("IX_EmailDeliveries_PasswordResetRequestId_CreatedAt");

        builder.HasIndex(e => new { e.TargetUserId, e.CreatedAt })
            .HasDatabaseName("IX_EmailDeliveries_TargetUserId_CreatedAt");

        builder.HasIndex(e => new { e.NormalizedRecipientEmail, e.NotificationKind, e.CreatedAt })
            .HasDatabaseName("IX_EmailDeliveries_Recipient_Kind_CreatedAt");

        builder.HasIndex(e => e.IdempotencyKey)
            .HasDatabaseName("IX_EmailDeliveries_IdempotencyKey_Sent")
            .IsUnique()
            .HasFilter("[IdempotencyKey] IS NOT NULL AND [Status] = 1 AND [IsDeleted] = 0");
    }
}
