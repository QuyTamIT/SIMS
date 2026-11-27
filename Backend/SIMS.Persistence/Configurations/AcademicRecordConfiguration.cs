using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Configurations;

public sealed class AcademicRecordConfiguration : IEntityTypeConfiguration<AcademicRecord>
{
    public void Configure(EntityTypeBuilder<AcademicRecord> builder)
    {
        builder.ConfigureBaseProperties("AcademicRecords");

        builder.Property(entity => entity.StudentId)
            .HasColumnName("StudentId")
            .HasColumnType("uniqueidentifier")
            .IsRequired(true);

        builder.Property(entity => entity.SemesterId)
            .HasColumnName("SemesterId")
            .HasColumnType("uniqueidentifier")
            .IsRequired(true);

        builder.Property(entity => entity.GPA)
            .HasColumnName("GPA")
            .HasColumnType("float")
            .IsRequired(true);

        builder.Property(entity => entity.CPA)
            .HasColumnName("CPA")
            .HasColumnType("float")
            .IsRequired(true);

        builder.Property(entity => entity.AcademicStatus)
            .HasColumnName("AcademicStatus")
            .HasColumnType("nvarchar(max)")
            .IsRequired(true);

        builder.HasOne(entity => entity.Semester)
            .WithMany(entity => entity.AcademicRecords)
            .HasForeignKey(entity => entity.SemesterId)
            .IsRequired(true)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_AcademicRecords_Semesters_SemesterId");

        builder.HasOne(entity => entity.Student)
            .WithMany(entity => entity.AcademicRecords)
            .HasForeignKey(entity => entity.StudentId)
            .IsRequired(true)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_AcademicRecords_Students_StudentId");

        builder.HasIndex(entity => entity.SemesterId)
            .HasDatabaseName("IX_AcademicRecords_SemesterId")
            .IsUnique(false);

        builder.HasIndex(entity => entity.StudentId)
            .HasDatabaseName("IX_AcademicRecords_StudentId")
            .IsUnique(false);
    }
}
