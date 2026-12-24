using ConfigVault.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConfigVault.Infrastructure.Persistence.Configurations;

internal sealed class ApplicationKeyConfiguration : IEntityTypeConfiguration<ApplicationKey>
{
    public void Configure(EntityTypeBuilder<ApplicationKey> b)
    {
        b.ToTable("ApplicationKeys", "dbo");
        b.HasKey(x => x.ApplicationKeyId);
        b.HasIndex(x => new { x.ApplicationId, x.KeyVersion }).IsUnique();
        b.Property(x => x.WrappedKey).HasColumnType("varbinary(512)").IsRequired();
        b.Property(x => x.CertThumbprint).HasMaxLength(64).IsRequired();
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.Property(x => x.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        b.HasOne(x => x.Application).WithMany(a => a.Keys).HasForeignKey(x => x.ApplicationId).OnDelete(DeleteBehavior.Restrict);
    }
}
