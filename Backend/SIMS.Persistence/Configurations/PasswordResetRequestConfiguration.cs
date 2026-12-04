using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Configurations;

public sealed class PasswordResetRequestConfiguration : IEntityTypeConfiguration<PasswordResetRequest>
{
    public void Configure(EntityTypeBuilder<PasswordResetRequest> builder)
    {
        builder.ConfigureBaseProperties("PasswordResetRequests");
        builder.Property(e => e.UpdatedAt).IsConcurrencyToken();

        builder.Property(e => e.Email)
            .HasColumnName("Email")
            .HasColumnType("nvarchar(254)")
            .HasMaxLength(254)
            .IsRequired();

        builder.Property(e => e.NormalizedEmail)
            .HasColumnName("NormalizedEmail")
            .HasColumnType("nvarchar(254)")
            .HasMaxLength(254)
            .IsRequired();

        builder.Property(e => e.AcademicCode)
            .HasColumnName("AcademicCode")
            .HasColumnType("nvarchar(64)")
            .HasMaxLength(64)
            .IsRequired(false);

        builder.Property(e => e.NormalizedAcademicCode)
            .HasColumnName("NormalizedAcademicCode")
            .HasColumnType("nvarchar(64)")
            .HasMaxLength(64)
            .IsRequired(false);

        builder.Property(e => e.Note)
            .HasColumnName("Note")
            .HasColumnType("nvarchar(500)")
            .HasMaxLength(500)
            .IsRequired(false);

        builder.Property(e => e.MatchedUserId)
            .HasColumnName("MatchedUserId")
            .HasColumnType("nvarchar(450)")
            .HasMaxLength(450)
            .IsRequired(false);

        builder.Property(e => e.Status)
            .HasColumnName("Status")
            .HasColumnType("int")
            .IsRequired();

        builder.Property(e => e.VerificationStatus)
            .HasColumnName("VerificationStatus")
            .HasColumnType("int")
            .IsRequired();

        builder.Property(e => e.VerifiedAt)
            .HasColumnName("VerifiedAt")
            .HasColumnType("datetime2")
            .IsRequired(false);

        builder.Property(e => e.VerifiedByUserId)
            .HasColumnName("VerifiedByUserId")
            .HasColumnType("nvarchar(450)")
            .HasMaxLength(450)
            .IsRequired(false);

        builder.Property(e => e.VerifiedByDisplay)
            .HasColumnName("VerifiedByDisplay")
            .HasColumnType("nvarchar(256)")
            .HasMaxLength(256)
            .IsRequired(false);

        builder.Property(e => e.VerificationSummary)
            .HasColumnName("VerificationSummary")
            .HasColumnType("nvarchar(500)")
            .HasMaxLength(500)
            .IsRequired(false);

        builder.Property(e => e.ReviewedByUserId)
            .HasColumnName("ReviewedByUserId")
            .HasColumnType("nvarchar(450)")
            .HasMaxLength(450)
            .IsRequired(false);

        builder.Property(e => e.ReviewedByDisplay)
            .HasColumnName("ReviewedByDisplay")
            .HasColumnType("nvarchar(256)")
            .HasMaxLength(256)
            .IsRequired(false);

        builder.Property(e => e.ReviewedAt)
            .HasColumnName("ReviewedAt")
            .HasColumnType("datetime2")
            .IsRequired(false);

        builder.Property(e => e.RejectionReason)
            .HasColumnName("RejectionReason")
            .HasColumnType("nvarchar(500)")
            .HasMaxLength(500)
            .IsRequired(false);

        builder.Property(e => e.SubmissionCount)
            .HasColumnName("SubmissionCount")
            .HasColumnType("int")
            .IsRequired();

        builder.Property(e => e.LastSubmittedAt)
            .HasColumnName("LastSubmittedAt")
            .HasColumnType("datetime2")
            .IsRequired();

        builder.HasIndex(e => e.NormalizedEmail)
            .HasDatabaseName("IX_PasswordResetRequests_NormalizedEmail_Pending")
            .IsUnique()
            .HasFilter("[Status] = 0 AND [IsDeleted] = 0");

        builder.HasIndex(e => new { e.Status, e.LastSubmittedAt })
            .HasDatabaseName("IX_PasswordResetRequests_Status_LastSubmittedAt");
    }
}
