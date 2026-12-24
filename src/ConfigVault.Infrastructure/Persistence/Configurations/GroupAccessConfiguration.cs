using ConfigVault.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConfigVault.Infrastructure.Persistence.Configurations;

internal sealed class GroupAccessConfiguration : IEntityTypeConfiguration<GroupAccess>
{
    public void Configure(EntityTypeBuilder<GroupAccess> b)
    {
        b.ToTable("GroupAccess", "dbo", t =>
            t.HasCheckConstraint("CK_GroupAccess_Role", "[Role] IN ('Viewer','Editor','Admin')"));
        b.HasKey(x => new { x.GroupId, x.ApplicationId, x.EnvironmentId });
        b.Property(x => x.Role).HasMaxLength(10).IsUnicode(false).IsRequired();
        b.HasOne(x => x.Group).WithMany(g => g.GroupAccesses).HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Application).WithMany(a => a.GroupAccesses).HasForeignKey(x => x.ApplicationId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Environment).WithMany(e => e.GroupAccesses).HasForeignKey(x => x.EnvironmentId).OnDelete(DeleteBehavior.Restrict);
    }
}
