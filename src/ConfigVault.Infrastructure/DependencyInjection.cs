using ConfigVault.Application.Abstractions.Persistence;
using ConfigVault.Application.Abstractions.Security;
using ConfigVault.Application.Common.Options;
using ConfigVault.Infrastructure.Persistence;
using ConfigVault.Infrastructure.Persistence.Repositories;
using ConfigVault.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ConfigVault.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddConfigVaultInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        bool isDevelopment)
    {
        var connectionString = configuration.GetConnectionString("ConfigVaultDb")
            ?? throw new InvalidOperationException("Connection string 'ConfigVaultDb' is not configured.");

        services.AddDbContext<ConfigVaultDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(ConfigVaultDbContext).Assembly.FullName);
                sql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null);
            }));

        // Repositories & Unit of Work
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IApplicationRepository, ApplicationRepository>();
        services.AddScoped<IEnvironmentRepository, EnvironmentRepository>();
        services.AddScoped<ISettingRepository, SettingRepository>();
        services.AddScoped<IApiClientRepository, ApiClientRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IGroupRepository, GroupRepository>();
        services.AddScoped<IAuditRepository, AuditRepository>();

        // Cryptography, certificates, tokens & MFA
        services.AddSingleton(sp =>
            new KeyCertificateProvider(
                sp.GetRequiredService<IOptions<SecurityOptions>>(),
                sp.GetRequiredService<ILogger<KeyCertificateProvider>>(),
                isDevelopment));

        services.AddSingleton<IEnvelopeEncryptionService, EnvelopeEncryptionService>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHasher, PasswordHasherService>();
        services.AddSingleton<ISecretHasher, SecretHasher>();
        services.AddSingleton<ITotpService, TotpService>();

        return services;
    }

    public static async Task InitializeConfigVaultDatabaseAsync(
        this IServiceProvider services,
        IConfiguration configuration,
        bool isDevelopment,
        CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ConfigVaultDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");
        await DbInitializer.InitializeAsync(db, hasher, configuration, logger, isDevelopment, ct);
    }
}
