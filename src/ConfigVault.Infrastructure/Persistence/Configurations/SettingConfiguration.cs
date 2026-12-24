using ConfigVault.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConfigVault.Infrastructure.Persistence.Configurations;

internal sealed class SettingConfiguration : IEntityTypeConfiguration<Setting>
{
    public void Configure(EntityTypeBuilder<Setting> b)
    {
        b.ToTable("Settings", "dbo", t =>
            t.HasCheckConstraint("CK_Settings_ValueType", "[ValueType] IN ('string','int','bool','json','url','secret')"));
        b.HasKey(x => x.SettingId);
        b.HasIndex(x => new { x.ApplicationId, x.EnvironmentId, x.KeyName }).IsUnique();
        b.Property(x => x.KeyName).HasMaxLength(200).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
        b.Property(x => x.ValueType).HasMaxLength(10).IsUnicode(false).HasDefaultValue("string").IsRequired();
        b.Property(x => x.IsSecret).HasDefaultValue(true);
        b.Property(x => x.IsClientVisible).HasDefaultValue(false);
        b.Property(x => x.CurrentVersion).HasDefaultValue(1);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.Property(x => x.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.UpdatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        b.HasOne(x => x.Application).WithMany(a => a.Settings).HasForeignKey(x => x.ApplicationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Environment).WithMany(e => e.Settings).HasForeignKey(x => x.EnvironmentId).OnDelete(DeleteBehavior.Restrict);
    }
}
