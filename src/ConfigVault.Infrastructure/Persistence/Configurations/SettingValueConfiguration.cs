using ConfigVault.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConfigVault.Infrastructure.Persistence.Configurations;

internal sealed class SettingValueConfiguration : IEntityTypeConfiguration<SettingValue>
{
    public void Configure(EntityTypeBuilder<SettingValue> b)
    {
        b.ToTable("SettingValues", "dbo");
        b.HasKey(x => x.SettingValueId);
        b.HasIndex(x => new { x.SettingId, x.Version }).IsUnique();
        b.Property(x => x.CipherValue).HasColumnType("varbinary(max)").IsRequired();
        b.Property(x => x.Nonce).HasColumnType("binary(12)").IsRequired();
        b.Property(x => x.AuthTag).HasColumnType("binary(16)").IsRequired();
        b.Property(x => x.ChangeNote).HasMaxLength(300);
        b.Property(x => x.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        b.HasOne(x => x.Setting).WithMany(s => s.Values).HasForeignKey(x => x.SettingId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ApplicationKey).WithMany(k => k.SettingValues).HasForeignKey(x => x.ApplicationKeyId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.CreatedByUser).WithMany().HasForeignKey(x => x.CreatedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
