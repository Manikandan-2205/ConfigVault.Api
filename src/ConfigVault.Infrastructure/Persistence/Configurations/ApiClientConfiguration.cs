using ConfigVault.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConfigVault.Infrastructure.Persistence.Configurations;

internal sealed class ApiClientConfiguration : IEntityTypeConfiguration<ApiClient>
{
    public void Configure(EntityTypeBuilder<ApiClient> b)
    {
        b.ToTable("ApiClients", "dbo");
        b.HasKey(x => x.ApiClientId);
        b.Property(x => x.ClientId).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.ClientId).IsUnique();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.SecretHash).HasColumnType("varbinary(64)");
        b.Property(x => x.SecretSalt).HasColumnType("varbinary(32)");
        b.Property(x => x.CertThumbprint).HasMaxLength(64);
        b.Property(x => x.AllowedIps).HasMaxLength(500);
        b.Property(x => x.ExpiresAt).HasColumnType("datetime2");
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.Property(x => x.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.LastUsedAt).HasColumnType("datetime2");
        b.HasOne(x => x.Application).WithMany(a => a.ApiClients).HasForeignKey(x => x.ApplicationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Environment).WithMany(e => e.ApiClients).HasForeignKey(x => x.EnvironmentId).OnDelete(DeleteBehavior.Restrict);
    }
}
