using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ConfigVault.Infrastructure.Persistence;

/// <summary>
/// Design-time factory so EF Core CLI commands (migrations add/script/update) run cleanly without booting certificates or web host.
/// </summary>
public sealed class ConfigVaultDbContextFactory : IDesignTimeDbContextFactory<ConfigVaultDbContext>
{
    public ConfigVaultDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("CONFIGVAULT_CONNECTION_STRING")
                               ?? "Server=localhost;Database=ConfigVault;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<ConfigVaultDbContext>();
        optionsBuilder.UseSqlServer(connectionString, sql =>
            sql.MigrationsAssembly(typeof(ConfigVaultDbContext).Assembly.FullName));

        return new ConfigVaultDbContext(optionsBuilder.Options);
    }
}
