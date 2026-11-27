using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SIMS.Persistence.Identity;

namespace SIMS.Persistence.Configurations;

internal static class IdentityConfiguration
{
    internal static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<IdentityRole>(builder =>
        {
            builder.ToTable("AspNetRoles");
            builder.HasKey(entity => entity.Id)
                .HasName("PK_AspNetRoles");

            builder.Property(entity => entity.Id)
                .HasColumnName("Id")
                .HasColumnType("nvarchar(450)")
                .HasMaxLength(450)
                .IsRequired(true);

            builder.Property(entity => entity.Name)
                .HasColumnName("Name")
                .HasColumnType("nvarchar(256)")
                .HasMaxLength(256)
                .IsRequired(false);

            builder.Property(entity => entity.NormalizedName)
                .HasColumnName("NormalizedName")
                .HasColumnType("nvarchar(256)")
                .HasMaxLength(256)
                .IsRequired(false);

            builder.Property(entity => entity.ConcurrencyStamp)
                .HasColumnName("ConcurrencyStamp")
                .HasColumnType("nvarchar(max)")
                .IsRequired(false);
            builder.Property(entity => entity.Id).ValueGeneratedNever();

            builder.HasIndex(entity => entity.NormalizedName)
                .HasDatabaseName("RoleNameIndex")
                .IsUnique(true)
                .HasFilter("[NormalizedName] IS NOT NULL");
        });

        modelBuilder.Entity<IdentityRoleClaim<string>>(builder =>
        {
            builder.ToTable("AspNetRoleClaims");
            builder.HasKey(entity => entity.Id)
                .HasName("PK_AspNetRoleClaims");

            builder.Property(entity => entity.Id)
                .HasColumnName("Id")
                .HasColumnType("int")
                .IsRequired(true)
                .UseIdentityColumn();

            builder.Property(entity => entity.RoleId)
                .HasColumnName("RoleId")
                .HasColumnType("nvarchar(450)")
                .HasMaxLength(450)
                .IsRequired(true);

            builder.Property(entity => entity.ClaimType)
                .HasColumnName("ClaimType")
                .HasColumnType("nvarchar(max)")
                .IsRequired(false);

            builder.Property(entity => entity.ClaimValue)
                .HasColumnName("ClaimValue")
                .HasColumnType("nvarchar(max)")
                .IsRequired(false);

            builder.HasIndex(entity => entity.RoleId)
                .HasDatabaseName("IX_AspNetRoleClaims_RoleId")
                .IsUnique(false);

            builder.HasOne<IdentityRole>().WithMany()
                .HasForeignKey(entity => entity.RoleId)
                .IsRequired().OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_AspNetRoleClaims_AspNetRoles_RoleId");
        });

        modelBuilder.Entity<IdentityUserClaim<string>>(builder =>
        {
            builder.ToTable("AspNetUserClaims");
            builder.HasKey(entity => entity.Id)
                .HasName("PK_AspNetUserClaims");

            builder.Property(entity => entity.Id)
                .HasColumnName("Id")
                .HasColumnType("int")
                .IsRequired(true)
                .UseIdentityColumn();

            builder.Property(entity => entity.UserId)
                .HasColumnName("UserId")
                .HasColumnType("nvarchar(450)")
                .HasMaxLength(450)
                .IsRequired(true);

            builder.Property(entity => entity.ClaimType)
                .HasColumnName("ClaimType")
                .HasColumnType("nvarchar(max)")
                .IsRequired(false);

            builder.Property(entity => entity.ClaimValue)
                .HasColumnName("ClaimValue")
                .HasColumnType("nvarchar(max)")
                .IsRequired(false);

            builder.HasIndex(entity => entity.UserId)
                .HasDatabaseName("IX_AspNetUserClaims_UserId")
                .IsUnique(false);

            builder.HasOne<AppUser>().WithMany()
                .HasForeignKey(entity => entity.UserId)
                .IsRequired().OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_AspNetUserClaims_AspNetUsers_UserId");
        });

        modelBuilder.Entity<IdentityUserLogin<string>>(builder =>
        {
            builder.ToTable("AspNetUserLogins");
            builder.HasKey(entity => new { entity.LoginProvider, entity.ProviderKey })
                .HasName("PK_AspNetUserLogins");

            builder.Property(entity => entity.LoginProvider)
                .HasColumnName("LoginProvider")
                .HasColumnType("nvarchar(450)")
                .HasMaxLength(450)
                .IsRequired(true);

            builder.Property(entity => entity.ProviderKey)
                .HasColumnName("ProviderKey")
                .HasColumnType("nvarchar(450)")
                .HasMaxLength(450)
                .IsRequired(true);

            builder.Property(entity => entity.ProviderDisplayName)
                .HasColumnName("ProviderDisplayName")
                .HasColumnType("nvarchar(max)")
                .IsRequired(false);

            builder.Property(entity => entity.UserId)
                .HasColumnName("UserId")
                .HasColumnType("nvarchar(450)")
                .HasMaxLength(450)
                .IsRequired(true);

            builder.HasIndex(entity => entity.UserId)
                .HasDatabaseName("IX_AspNetUserLogins_UserId")
                .IsUnique(false);

            builder.HasOne<AppUser>().WithMany()
                .HasForeignKey(entity => entity.UserId)
                .IsRequired().OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_AspNetUserLogins_AspNetUsers_UserId");
        });

        modelBuilder.Entity<IdentityUserRole<string>>(builder =>
        {
            builder.ToTable("AspNetUserRoles");
            builder.HasKey(entity => new { entity.UserId, entity.RoleId })
                .HasName("PK_AspNetUserRoles");

            builder.Property(entity => entity.UserId)
                .HasColumnName("UserId")
                .HasColumnType("nvarchar(450)")
                .HasMaxLength(450)
                .IsRequired(true);

            builder.Property(entity => entity.RoleId)
                .HasColumnName("RoleId")
                .HasColumnType("nvarchar(450)")
                .HasMaxLength(450)
                .IsRequired(true);

            builder.HasIndex(entity => entity.RoleId)
                .HasDatabaseName("IX_AspNetUserRoles_RoleId")
                .IsUnique(false);

            builder.HasOne<IdentityRole>().WithMany()
                .HasForeignKey(entity => entity.RoleId)
                .IsRequired().OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_AspNetUserRoles_AspNetRoles_RoleId");

            builder.HasOne<AppUser>().WithMany()
                .HasForeignKey(entity => entity.UserId)
                .IsRequired().OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_AspNetUserRoles_AspNetUsers_UserId");
        });

        modelBuilder.Entity<IdentityUserToken<string>>(builder =>
        {
            builder.ToTable("AspNetUserTokens");
            builder.HasKey(entity => new { entity.UserId, entity.LoginProvider, entity.Name })
                .HasName("PK_AspNetUserTokens");

            builder.Property(entity => entity.UserId)
                .HasColumnName("UserId")
                .HasColumnType("nvarchar(450)")
                .HasMaxLength(450)
                .IsRequired(true);

            builder.Property(entity => entity.LoginProvider)
                .HasColumnName("LoginProvider")
                .HasColumnType("nvarchar(450)")
                .HasMaxLength(450)
                .IsRequired(true);

            builder.Property(entity => entity.Name)
                .HasColumnName("Name")
                .HasColumnType("nvarchar(450)")
                .HasMaxLength(450)
                .IsRequired(true);

            builder.Property(entity => entity.Value)
                .HasColumnName("Value")
                .HasColumnType("nvarchar(max)")
                .IsRequired(false);

            builder.HasOne<AppUser>().WithMany()
                .HasForeignKey(entity => entity.UserId)
                .IsRequired().OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_AspNetUserTokens_AspNetUsers_UserId");
        });

    }
}
