using ConfigVault.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConfigVault.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("Users", "dbo");
        b.HasKey(x => x.UserId);
        b.Property(x => x.UserName).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.UserName).IsUnique();
        b.Property(x => x.DisplayName).HasMaxLength(200).IsRequired();
        b.Property(x => x.Email).HasMaxLength(200);
        b.Property(x => x.PasswordHash).HasMaxLength(500);
        b.Property(x => x.WindowsSid).HasMaxLength(184);
        b.HasIndex(x => x.WindowsSid).IsUnique().HasFilter("[WindowsSid] IS NOT NULL");
        b.Property(x => x.MfaSecretEncrypted).HasColumnType("varbinary(512)");
        b.Property(x => x.MfaEnabled).HasDefaultValue(false);
        b.Property(x => x.FailedCount).HasDefaultValue(0);
        b.Property(x => x.LockoutEndAt).HasColumnType("datetime2");
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.Property(x => x.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.LastLoginAt).HasColumnType("datetime2");
    }
}
