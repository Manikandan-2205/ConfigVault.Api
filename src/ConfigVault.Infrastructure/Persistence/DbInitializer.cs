using System.Security.Cryptography;
using ConfigVault.Application.Abstractions.Security;
using ConfigVault.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ConfigVault.Infrastructure.Persistence;

public static class DbInitializer
{
    public static async Task InitializeAsync(
        ConfigVaultDbContext db,
        IPasswordHasher passwordHasher,
        IConfiguration configuration,
        ILogger logger,
        bool isDevelopment,
        CancellationToken ct = default)
    {
        await db.Database.MigrateAsync(ct);

        // Ensure default environments exist even if seed migration was customized.
        if (!await db.Environments.AnyAsync(ct))
        {
            db.Environments.AddRange(
                new EnvironmentEntity { Name = "Dev", SortOrder = 1 },
                new EnvironmentEntity { Name = "Test", SortOrder = 2 },
                new EnvironmentEntity { Name = "Prod", SortOrder = 3 });
            await db.SaveChangesAsync(ct);
        }

        // Ensure System Administrators group exists.
        var sysAdminGroup = await db.Groups.FirstOrDefaultAsync(g => g.Name == "System Administrators", ct);
        if (sysAdminGroup is null)
        {
            sysAdminGroup = new Group
            {
                Name = "System Administrators",
                Description = "Full access to manage applications, settings, users, groups, API clients, and audit logs.",
                IsSystemAdmin = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            db.Groups.Add(sysAdminGroup);
            await db.SaveChangesAsync(ct);
        }

        // Bootstrap first admin user ONLY if no users exist yet.
        if (!await db.Users.AnyAsync(ct))
        {
            var envPassword = configuration["CONFIGVAULT_BOOTSTRAP_ADMIN_PASSWORD"]
                              ?? configuration["Seed:BootstrapAdminPassword"];

            if (string.IsNullOrWhiteSpace(envPassword))
            {
                if (!isDevelopment)
                {
                    logger.LogWarning(
                        "No users exist in ConfigVault. Set CONFIGVAULT_BOOTSTRAP_ADMIN_PASSWORD to create the initial System Admin user.");
                    return;
                }

                envPassword = GenerateStrongDevPassword();
                var credPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "ConfigVault",
                    "dev-admin-credentials.txt");
                Directory.CreateDirectory(Path.GetDirectoryName(credPath)!);
                await File.WriteAllTextAsync(
                    credPath,
                    $"ConfigVault Development Bootstrap Admin\r\nUserName: admin\r\nPassword: {envPassword}\r\nChange this password after first login and delete this file.\r\n",
                    ct);
                logger.LogWarning(
                    "Created initial DEV admin user 'admin'. Temporary credentials written to {Path}. Change password and delete the file.",
                    credPath);
            }

            var adminUser = new User
            {
                UserName = "admin",
                DisplayName = "System Administrator",
                PasswordHash = passwordHasher.Hash(envPassword),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            adminUser.UserGroups.Add(new UserGroup
            {
                GroupId = sysAdminGroup.GroupId,
                AssignedAt = DateTime.UtcNow
            });

            db.Users.Add(adminUser);
            await db.SaveChangesAsync(ct);
        }
    }

    private static string GenerateStrongDevPassword()
    {
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lower = "abcdefghijkmnopqrstuvwxyz";
        const string digits = "23456789";
        const string symbols = "!@#$%&*-_";
        const string all = upper + lower + digits + symbols;

        Span<char> chars = stackalloc char[20];
        chars[0] = upper[RandomNumberGenerator.GetInt32(upper.Length)];
        chars[1] = lower[RandomNumberGenerator.GetInt32(lower.Length)];
        chars[2] = digits[RandomNumberGenerator.GetInt32(digits.Length)];
        chars[3] = symbols[RandomNumberGenerator.GetInt32(symbols.Length)];
        for (var i = 4; i < chars.Length; i++)
        {
            chars[i] = all[RandomNumberGenerator.GetInt32(all.Length)];
        }

        RandomNumberGenerator.Shuffle(chars);
        return new string(chars);
    }
}
