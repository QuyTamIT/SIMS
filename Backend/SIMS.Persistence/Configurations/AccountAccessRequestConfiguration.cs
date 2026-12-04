using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Configurations;

public sealed class AccountAccessRequestConfiguration : IEntityTypeConfiguration<AccountAccessRequest>
{
    public void Configure(EntityTypeBuilder<AccountAccessRequest> builder)
    {
        builder.ConfigureBaseProperties("AccountAccessRequests");
        builder.Property(e => e.UpdatedAt).IsConcurrencyToken();

        builder.Property(e => e.FullName)
            .HasColumnName("FullName")
            .HasColumnType("nvarchar(128)")
            .HasMaxLength(128)
            .IsRequired();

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

        builder.Property(e => e.RequestedRole)
            .HasColumnName("RequestedRole")
            .HasColumnType("nvarchar(32)")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(e => e.AcademicCode)
            .HasColumnName("AcademicCode")
            .HasColumnType("nvarchar(64)")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(e => e.NormalizedAcademicCode)
            .HasColumnName("NormalizedAcademicCode")
            .HasColumnType("nvarchar(64)")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(e => e.DepartmentId)
            .HasColumnName("DepartmentId")
            .HasColumnType("uniqueidentifier")
            .IsRequired(false);

        builder.Property(e => e.Note)
            .HasColumnName("Note")
            .HasColumnType("nvarchar(500)")
            .HasMaxLength(500)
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

        builder.Property(e => e.CreatedUserId)
            .HasColumnName("CreatedUserId")
            .HasColumnType("nvarchar(450)")
            .HasMaxLength(450)
            .IsRequired(false);

        builder.Property(e => e.LinkedProfileId)
            .HasColumnName("LinkedProfileId")
            .HasColumnType("uniqueidentifier")
            .IsRequired(false);

        builder.HasOne(e => e.Department)
            .WithMany()
            .HasForeignKey(e => e.DepartmentId)
            .HasConstraintName("FK_AccountAccessRequests_Departments_DepartmentId")
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired(false);

        builder.HasIndex(e => e.NormalizedEmail)
            .HasDatabaseName("IX_AccountAccessRequests_NormalizedEmail_Pending")
            .IsUnique()
            .HasFilter("[Status] = 0 AND [IsDeleted] = 0");

        builder.HasIndex(e => new { e.RequestedRole, e.NormalizedAcademicCode })
            .HasDatabaseName("IX_AccountAccessRequests_Role_Code_Pending")
            .IsUnique()
            .HasFilter("[Status] = 0 AND [IsDeleted] = 0");

        builder.HasIndex(e => new { e.Status, e.CreatedAt })
            .HasDatabaseName("IX_AccountAccessRequests_Status_CreatedAt");

        builder.HasIndex(e => e.DepartmentId)
            .HasDatabaseName("IX_AccountAccessRequests_DepartmentId");
    }
}
