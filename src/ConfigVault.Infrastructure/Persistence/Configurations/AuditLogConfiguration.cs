using ConfigVault.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConfigVault.Infrastructure.Persistence.Configurations;

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable("AuditLogs", "dbo");
        b.HasKey(x => x.AuditId);
        b.Property(x => x.OccurredAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.ActorType).HasMaxLength(10).IsUnicode(false).IsRequired();
        b.Property(x => x.ActorName).HasMaxLength(100).IsRequired();
        b.Property(x => x.Action).HasMaxLength(50).IsUnicode(false).IsRequired();
        b.Property(x => x.Target).HasMaxLength(200);
        b.Property(x => x.Details).HasMaxLength(500);
        b.Property(x => x.IpAddress).HasMaxLength(45).IsUnicode(false);
        b.Property(x => x.CorrelationId).HasMaxLength(64).IsUnicode(false);
        b.HasIndex(x => x.OccurredAt);
        b.HasIndex(x => new { x.ApplicationId, x.OccurredAt });
        b.HasIndex(x => new { x.ActorName, x.OccurredAt });
    }
}
