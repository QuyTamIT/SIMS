using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIMS.Persistence.Identity;

namespace SIMS.Persistence.Configurations;

public sealed class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.ToTable("AspNetUsers");
        builder.HasKey(user => user.Id).HasName("PK_AspNetUsers");

        builder.Property(entity => entity.Id)
            .HasColumnName("Id")
            .HasColumnType("nvarchar(450)")
            .HasMaxLength(450)
            .IsRequired(true);

        builder.Property(entity => entity.FirstName)
            .HasColumnName("FirstName")
            .HasColumnType("nvarchar(max)")
            .IsRequired(true);

        builder.Property(entity => entity.LastName)
            .HasColumnName("LastName")
            .HasColumnType("nvarchar(max)")
            .IsRequired(true);

        builder.Property(entity => entity.IsActive)
            .HasColumnName("IsActive")
            .HasColumnType("bit")
            .IsRequired(true);

        builder.Property(entity => entity.CreatedAt)
            .HasColumnName("CreatedAt")
            .HasColumnType("datetime2")
            .IsRequired(true);

        builder.Property(entity => entity.UserName)
            .HasColumnName("UserName")
            .HasColumnType("nvarchar(256)")
            .HasMaxLength(256)
            .IsRequired(false);

        builder.Property(entity => entity.NormalizedUserName)
            .HasColumnName("NormalizedUserName")
            .HasColumnType("nvarchar(256)")
            .HasMaxLength(256)
            .IsRequired(false);

        builder.Property(entity => entity.Email)
            .HasColumnName("Email")
            .HasColumnType("nvarchar(256)")
            .HasMaxLength(256)
            .IsRequired(false);

        builder.Property(entity => entity.NormalizedEmail)
            .HasColumnName("NormalizedEmail")
            .HasColumnType("nvarchar(256)")
            .HasMaxLength(256)
            .IsRequired(false);

        builder.Property(entity => entity.EmailConfirmed)
            .HasColumnName("EmailConfirmed")
            .HasColumnType("bit")
            .IsRequired(true);

        builder.Property(entity => entity.PasswordHash)
            .HasColumnName("PasswordHash")
            .HasColumnType("nvarchar(max)")
            .IsRequired(false);

        builder.Property(entity => entity.SecurityStamp)
            .HasColumnName("SecurityStamp")
            .HasColumnType("nvarchar(max)")
            .IsRequired(false);

        builder.Property(entity => entity.ConcurrencyStamp)
            .HasColumnName("ConcurrencyStamp")
            .HasColumnType("nvarchar(max)")
            .IsRequired(false);

        builder.Property(entity => entity.PhoneNumber)
            .HasColumnName("PhoneNumber")
            .HasColumnType("nvarchar(max)")
            .IsRequired(false);

        builder.Property(entity => entity.PhoneNumberConfirmed)
            .HasColumnName("PhoneNumberConfirmed")
            .HasColumnType("bit")
            .IsRequired(true);

        builder.Property(entity => entity.TwoFactorEnabled)
            .HasColumnName("TwoFactorEnabled")
            .HasColumnType("bit")
            .IsRequired(true);

        builder.Property(entity => entity.LockoutEnd)
            .HasColumnName("LockoutEnd")
            .HasColumnType("datetimeoffset")
            .IsRequired(false);

        builder.Property(entity => entity.LockoutEnabled)
            .HasColumnName("LockoutEnabled")
            .HasColumnType("bit")
            .IsRequired(true);

        builder.Property(entity => entity.AccessFailedCount)
            .HasColumnName("AccessFailedCount")
            .HasColumnType("int")
            .IsRequired(true);

        builder.Property(user => user.Id).ValueGeneratedNever();

        builder.HasIndex(entity => entity.NormalizedEmail)
            .HasDatabaseName("EmailIndex")
            .IsUnique(false);

        builder.HasIndex(entity => entity.NormalizedUserName)
            .HasDatabaseName("UserNameIndex")
            .IsUnique(true)
            .HasFilter("[NormalizedUserName] IS NOT NULL");

        builder.HasMany(user => user.Students)
            .WithOne()
            .HasForeignKey(profile => profile.UserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("FK_Students_AspNetUsers_UserId");

        builder.HasMany(user => user.Faculties)
            .WithOne()
            .HasForeignKey(profile => profile.UserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("FK_Faculties_AspNetUsers_UserId");
    }
}
