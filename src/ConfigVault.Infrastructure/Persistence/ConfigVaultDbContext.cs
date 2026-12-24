using ConfigVault.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ConfigVault.Infrastructure.Persistence;

public sealed class ConfigVaultDbContext(DbContextOptions<ConfigVaultDbContext> options) : DbContext(options)
{
    public DbSet<Domain.Entities.Application> Applications => Set<Domain.Entities.Application>();
    public DbSet<EnvironmentEntity> Environments => Set<EnvironmentEntity>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Group> Groups => Set<Group>();
    public DbSet<UserGroup> UserGroups => Set<UserGroup>();
    public DbSet<GroupAccess> GroupAccesses => Set<GroupAccess>();
    public DbSet<ApplicationKey> ApplicationKeys => Set<ApplicationKey>();
    public DbSet<Setting> Settings => Set<Setting>();
    public DbSet<SettingValue> SettingValues => Set<SettingValue>();
    public DbSet<ApiClient> ApiClients => Set<ApiClient>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ConfigVaultDbContext).Assembly);
    }
}
