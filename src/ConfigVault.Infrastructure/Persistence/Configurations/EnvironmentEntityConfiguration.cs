using ConfigVault.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConfigVault.Infrastructure.Persistence.Configurations;

internal sealed class EnvironmentEntityConfiguration : IEntityTypeConfiguration<EnvironmentEntity>
{
    public void Configure(EntityTypeBuilder<EnvironmentEntity> b)
    {
        b.ToTable("Environments", "dbo");
        b.HasKey(x => x.EnvironmentId);
        b.Property(x => x.Name).HasMaxLength(20).IsRequired();
        b.HasIndex(x => x.Name).IsUnique();
        b.Property(x => x.SortOrder).HasDefaultValue(0);

        b.HasData(
            new EnvironmentEntity { EnvironmentId = 1, Name = "Dev", SortOrder = 1 },
            new EnvironmentEntity { EnvironmentId = 2, Name = "Test", SortOrder = 2 },
            new EnvironmentEntity { EnvironmentId = 3, Name = "Prod", SortOrder = 3 }
        );
    }
}
