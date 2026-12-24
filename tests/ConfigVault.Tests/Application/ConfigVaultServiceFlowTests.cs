using System.Buffers.Binary;
using System.Security.Cryptography;
using ConfigVault.Application.Abstractions.Security;
using ConfigVault.Application.Common.Options;
using ConfigVault.Application.Features.ApiClients;
using ConfigVault.Application.Features.ApiClients.Models;
using ConfigVault.Application.Features.ApiClients.Validators;
using ConfigVault.Application.Features.Applications;
using ConfigVault.Application.Features.Applications.Models;
using ConfigVault.Application.Features.Applications.Validators;
using ConfigVault.Application.Features.Audit;
using ConfigVault.Application.Features.Auth;
using ConfigVault.Application.Features.Auth.Models;
using ConfigVault.Application.Features.Auth.Validators;
using ConfigVault.Application.Features.Configuration;
using ConfigVault.Application.Features.Groups;
using ConfigVault.Application.Features.Groups.Models;
using ConfigVault.Application.Features.Groups.Validators;
using ConfigVault.Application.Features.Settings;
using ConfigVault.Application.Features.Settings.Models;
using ConfigVault.Application.Features.Settings.Validators;
using ConfigVault.Application.Features.Users;
using ConfigVault.Application.Features.Users.Validators;
using ConfigVault.Domain.Entities;
using ConfigVault.Domain.Enums;
using ConfigVault.Infrastructure.Persistence;
using ConfigVault.Infrastructure.Persistence.Repositories;
using ConfigVault.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace ConfigVault.Tests.Application;

public sealed class ConfigVaultServiceFlowTests : IDisposable
{
    private readonly ConfigVaultDbContext _db;
    private readonly KeyCertificateProvider _certs;
    private readonly FakeCurrentUser _currentUser = new();
    private readonly EnvelopeEncryptionService _encryption;
    private readonly JwtTokenService _jwt;
    private readonly PasswordHasherService _pwHasher = new();
    private readonly SecretHasher _secretHasher = new();
    private readonly TotpService _totp = new();

    private readonly AuditService _audit;
    private readonly ApplicationService _appService;
    private readonly SettingService _settingService;
    private readonly ApiClientService _clientService;
    private readonly AuthService _authService;
    private readonly ConfigReadService _configReadService;
    private readonly UserService _userService;
    private readonly GroupService _groupService;

    public ConfigVaultServiceFlowTests()
    {
        var dbOptions = new DbContextOptionsBuilder<ConfigVaultDbContext>()
            .UseInMemoryDatabase($"ConfigVaultTest_{Guid.NewGuid():N}")
            .Options;
        _db = new ConfigVaultDbContext(dbOptions);
        _db.Environments.AddRange(
            new EnvironmentEntity { EnvironmentId = 1, Name = "Dev", SortOrder = 1 },
            new EnvironmentEntity { EnvironmentId = 2, Name = "Test", SortOrder = 2 },
            new EnvironmentEntity { EnvironmentId = 3, Name = "Prod", SortOrder = 3 });
        _db.SaveChanges();

        var secOptions = Options.Create(new SecurityOptions
        {
            MaxFailedLoginAttempts = 3,
            LockoutMinutes = 15
        });
        var jwtOptions = Options.Create(new JwtOptions());

        _certs = new KeyCertificateProvider(secOptions, NullLogger<KeyCertificateProvider>.Instance, isDevelopment: true);
        _encryption = new EnvelopeEncryptionService(_certs);
        _jwt = new JwtTokenService(_certs, jwtOptions);

        var uow = new UnitOfWork(_db);
        var apps = new ApplicationRepository(_db);
        var envs = new EnvironmentRepository(_db);
        var settings = new SettingRepository(_db);
        var clients = new ApiClientRepository(_db);
        var users = new UserRepository(_db);
        var groups = new GroupRepository(_db);
        var audits = new AuditRepository(_db);

        _audit = new AuditService(audits, apps, envs, settings, clients, users, groups, _currentUser, uow);
        _appService = new ApplicationService(apps, envs, users, _encryption, _currentUser, _audit, uow,
            new CreateApplicationRequestValidator(), new UpdateApplicationRequestValidator());
        _settingService = new SettingService(settings, apps, envs, users, _encryption, _currentUser, _audit, uow,
            new CreateSettingRequestValidator(), new UpdateSettingRequestValidator());
        _clientService = new ApiClientService(clients, apps, envs, _secretHasher, _currentUser, _audit, uow,
            new CreateApiClientRequestValidator(), new UpdateApiClientRequestValidator());
        _authService = new AuthService(clients, users, apps, envs, _pwHasher, _secretHasher, _totp, _encryption, _jwt,
            _currentUser, _audit, uow, secOptions,
            new AppTokenRequestValidator(), new WindowsAuthRequestValidator(),
            new AdminLoginRequestValidator(), new MfaVerifyRequestValidator(), new ChangePasswordRequestValidator());
        _configReadService = new ConfigReadService(settings, clients, _encryption, _currentUser, _audit);
        _userService = new UserService(users, groups, _pwHasher, _currentUser, _audit, uow,
            new CreateUserRequestValidator(), new UpdateUserRequestValidator(), new ResetPasswordRequestValidator());
        _groupService = new GroupService(groups, users, apps, envs, _currentUser, _audit, uow,
            new CreateGroupRequestValidator(), new UpdateGroupRequestValidator(), new SetGroupAccessRequestValidator());
    }

    [Fact]
    public async Task EndToEnd_Encryption_Versioning_Rollback_KeyRotation_And_ScopeIsolation()
    {
        // Seed system admin
        var adminGroup = new Group { Name = "SysAdmins", IsSystemAdmin = true, IsActive = true };
        var admin = new User
        {
            UserName = "admin",
            DisplayName = "Admin",
            PasswordHash = _pwHasher.Hash("Strong!Admin123"),
            IsActive = true
        };
        admin.UserGroups.Add(new UserGroup { Group = adminGroup });
        _db.Users.Add(admin);
        await _db.SaveChangesAsync();

        _currentUser.AsAdmin(admin.UserId, "admin", isSystemAdmin: true);

        // Create two apps (same key name, isolated values)
        var appA = (await _appService.CreateAsync(new CreateApplicationRequest("BillingWeb", "Billing Web", null))).Value;
        var appB = (await _appService.CreateAsync(new CreateApplicationRequest("StockDesktop", "Stock Desktop", null))).Value;

        var s1 = (await _settingService.CreateAsync(new CreateSettingRequest(
            appA.ApplicationId, 3, "ConnectionStrings:Main", "Server=prod-a;Pwd=1", "DB", "string", true, false))).Value;
        await _settingService.CreateAsync(new CreateSettingRequest(
            appA.ApplicationId, 3, "Ui:Theme", "Light", "Theme", "string", false, true));
        await _settingService.CreateAsync(new CreateSettingRequest(
            appB.ApplicationId, 3, "ConnectionStrings:Main", "Server=prod-b;Pwd=2", "DB", "string", true, false));

        // Admin list never returns plaintext
        var listed = (await _settingService.SearchAsync(appA.ApplicationId, 3, null, false)).Value;
        Assert.All(listed, s => Assert.DoesNotContain("prod-a", s.DisplayValue));

        // Update -> v2, Rotate app key, Rollback -> v3
        await _settingService.UpdateAsync(s1.SettingId, new UpdateSettingRequest("Server=prod-a;Pwd=2", "DB", "string", true, false, true, "rotate pwd"));
        var rotated = await _appService.RotateKeyAsync(appA.ApplicationId);
        Assert.Equal(2, rotated.Value.ActiveKeyVersion);
        await _settingService.RollbackAsync(s1.SettingId, new RollbackSettingRequest(1, "restore v1"));

        var revealed = (await _settingService.RevealAsync(s1.SettingId)).Value;
        Assert.Equal(3, revealed.Version);
        Assert.Equal("Server=prod-a;Pwd=1", revealed.Value);

        // App token for BillingWeb/PROD reads ONLY BillingWeb/PROD
        var createdClient = (await _clientService.CreateAsync(new CreateApiClientRequest(
            "billing-prod-svc", "Billing PROD", appA.ApplicationId, 3, true, null, "10.0.0.0/8"))).Value;
        Assert.NotNull(createdClient.ClientSecret);

        _currentUser.AsAnonymous("192.168.1.99");
        var deniedIp = await _authService.IssueAppTokenAsync(new AppTokenRequest("billing-prod-svc", createdClient.ClientSecret), null);
        Assert.True(deniedIp.IsFailed);

        _currentUser.AsAnonymous("10.0.1.5");
        var tokenRes = await _authService.IssueAppTokenAsync(new AppTokenRequest("billing-prod-svc", createdClient.ClientSecret), null);
        Assert.True(tokenRes.IsSuccess);

        _currentUser.AsClient(createdClient.Client.ApiClientId, "billing-prod-svc", appA.ApplicationId, "BillingWeb", 3, "Prod", "10.0.1.5");
        var appValues = (await _configReadService.GetManyAsync(null)).Value;
        Assert.Equal(2, appValues.Count);
        Assert.Equal("Server=prod-a;Pwd=1", appValues.Single(v => v.Key == "ConnectionStrings:Main").Value);

        // Desktop Windows token sees ONLY IsClientVisible = true settings
        _currentUser.AsDesktopUser(admin.UserId, "admin", appA.ApplicationId, "BillingWeb", 3, "Prod", "10.0.1.5");
        var desktopValues = (await _configReadService.GetManyAsync(null)).Value;
        Assert.Single(desktopValues);
        Assert.Equal("Ui:Theme", desktopValues[0].Key);

        // Audit logs never contain secret plaintext values
        var allAudits = await _db.AuditLogs.ToListAsync();
        Assert.All(allAudits, log =>
        {
            Assert.DoesNotContain("Server=prod-a", log.Details ?? string.Empty);
            Assert.DoesNotContain(createdClient.ClientSecret, log.Details ?? string.Empty);
        });
    }

    [Fact]
    public async Task Login_Lockout_And_ViewerRbac_And_MfaChallenge()
    {
        var viewerGroup = (await CreateViewerGroupWithUserAsync()).Group;
        var admin = new User
        {
            UserName = "secadmin",
            DisplayName = "Sec Admin",
            PasswordHash = _pwHasher.Hash("Correct!Pass99"),
            IsActive = true
        };
        var sysGroup = new Group { Name = "SystemAdmins2", IsSystemAdmin = true, IsActive = true };
        admin.UserGroups.Add(new UserGroup { Group = sysGroup });
        _db.Users.Add(admin);
        await _db.SaveChangesAsync();

        // 3 failed logins lock the account
        _currentUser.AsAnonymous("127.0.0.1");
        Assert.True((await _authService.AdminLoginAsync(new AdminLoginRequest("secadmin", "wrong1"))).IsFailed);
        Assert.True((await _authService.AdminLoginAsync(new AdminLoginRequest("secadmin", "wrong2"))).IsFailed);
        var lockResult = await _authService.AdminLoginAsync(new AdminLoginRequest("secadmin", "wrong3"));
        Assert.True(lockResult.IsFailed);
        Assert.Contains(lockResult.Errors, e => e.Message.Contains("locked", StringComparison.OrdinalIgnoreCase));

        // Even correct password is rejected while locked
        var lockedAttempt = await _authService.AdminLoginAsync(new AdminLoginRequest("secadmin", "Correct!Pass99"));
        Assert.True(lockedAttempt.IsFailed);

        // Unlock & enroll MFA
        _currentUser.AsAdmin(admin.UserId, "secadmin", isSystemAdmin: true);
        Assert.True((await _userService.UnlockAsync(admin.UserId)).IsSuccess);
        var setup = (await _authService.SetupMfaAsync()).Value;
        var validCode = ComputeCurrentTotp(setup.ManualEntryKey);
        Assert.True((await _authService.ConfirmMfaAsync(new MfaConfirmRequest(validCode))).IsSuccess);

        // Login now demands MFA challenge, and challenge token is rejected by ValidateMfaChallengeToken only for access misuse
        _currentUser.AsAnonymous("127.0.0.1");
        var loginRes = (await _authService.AdminLoginAsync(new AdminLoginRequest("secadmin", "Correct!Pass99"))).Value;
        Assert.True(loginRes.MfaRequired);
        Assert.NotNull(loginRes.ChallengeToken);
        Assert.Null(loginRes.Token);

        var verifyRes = await _authService.VerifyMfaAsync(new MfaVerifyRequest(loginRes.ChallengeToken, ComputeCurrentTotp(setup.ManualEntryKey)));
        Assert.True(verifyRes.IsSuccess);
        Assert.True(verifyRes.Value.MfaEnabled);

        // Viewer cannot reveal setting
        _currentUser.AsAdmin(admin.UserId, "secadmin", isSystemAdmin: true);
        var app = (await _appService.CreateAsync(new CreateApplicationRequest("HrApp", "HR", null))).Value;
        await _groupService.SetAccessAsync(viewerGroup.GroupId, new SetGroupAccessRequest(app.ApplicationId, 1, AppRoles.Viewer));
        var setting = (await _settingService.CreateAsync(new CreateSettingRequest(app.ApplicationId, 1, "Api:Key", "top-secret", null))).Value;

        var viewer = await _db.Users.FirstAsync(u => u.UserName == "viewer1");
        _currentUser.AsAdmin(viewer.UserId, "viewer1", isSystemAdmin: false);
        Assert.True((await _settingService.SearchAsync(app.ApplicationId, 1, null, false)).IsSuccess);
        Assert.True((await _settingService.RevealAsync(setting.SettingId)).IsFailed);
    }

    private async Task<(Group Group, User User)> CreateViewerGroupWithUserAsync()
    {
        var g = new Group { Name = "Viewers", IsSystemAdmin = false, IsActive = true };
        var u = new User { UserName = "viewer1", DisplayName = "Viewer", PasswordHash = _pwHasher.Hash("Viewer!Pass123"), IsActive = true };
        u.UserGroups.Add(new UserGroup { Group = g });
        _db.Users.Add(u);
        await _db.SaveChangesAsync();
        return (g, u);
    }

    private static string ComputeCurrentTotp(string base32Secret)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var bits = 0;
        var buffer = 0;
        var bytes = new List<byte>();
        foreach (var c in base32Secret)
        {
            buffer = (buffer << 5) | alphabet.IndexOf(c);
            bits += 5;
            if (bits >= 8)
            {
                bits -= 8;
                bytes.Add((byte)((buffer >> bits) & 0xFF));
            }
        }

        Span<byte> counterBytes = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counterBytes, DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30);
        Span<byte> hash = stackalloc byte[20];
        HMACSHA1.HashData(bytes.ToArray(), counterBytes, hash);
        var offset = hash[^1] & 0x0F;
        var binary = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        return (binary % 1_000_000).ToString("D6");
    }

    public void Dispose()
    {
        _db.Dispose();
        _certs.Dispose();
    }

    private sealed class FakeCurrentUser : ICurrentUserService
    {
        public bool IsAuthenticated { get; private set; }
        public string ActorType { get; private set; } = ActorTypes.System;
        public string ActorName { get; private set; } = "system";
        public int? UserId { get; private set; }
        public int? ApiClientId { get; private set; }
        public string? ClientId { get; private set; }
        public int? ApplicationId { get; private set; }
        public string? ApplicationCode { get; private set; }
        public int? EnvironmentId { get; private set; }
        public string? EnvironmentName { get; private set; }
        public bool IsSystemAdmin { get; private set; }
        public bool IsClientVisibleOnly { get; private set; }
        public string? TokenPurpose { get; private set; }
        public string? IpAddress { get; private set; } = "127.0.0.1";
        public string? CorrelationId => "test-trace";

        public void AsAnonymous(string ip)
        {
            IsAuthenticated = false; ActorType = ActorTypes.System; ActorName = "anon";
            UserId = null; ApiClientId = null; ClientId = null; ApplicationId = null; EnvironmentId = null;
            IsSystemAdmin = false; IsClientVisibleOnly = false; IpAddress = ip;
        }

        public void AsAdmin(int userId, string userName, bool isSystemAdmin)
        {
            IsAuthenticated = true; ActorType = ActorTypes.User; ActorName = userName;
            UserId = userId; ApiClientId = null; ClientId = null; ApplicationId = null; EnvironmentId = null;
            IsSystemAdmin = isSystemAdmin; IsClientVisibleOnly = false; IpAddress = "127.0.0.1";
        }

        public void AsClient(int apiClientId, string clientId, int appId, string appCode, int envId, string envName, string ip)
        {
            IsAuthenticated = true; ActorType = ActorTypes.Client; ActorName = clientId;
            UserId = null; ApiClientId = apiClientId; ClientId = clientId;
            ApplicationId = appId; ApplicationCode = appCode; EnvironmentId = envId; EnvironmentName = envName;
            IsSystemAdmin = false; IsClientVisibleOnly = false; IpAddress = ip;
        }

        public void AsDesktopUser(int userId, string userName, int appId, string appCode, int envId, string envName, string ip)
        {
            IsAuthenticated = true; ActorType = ActorTypes.DesktopUser; ActorName = userName;
            UserId = userId; ApiClientId = null; ClientId = null;
            ApplicationId = appId; ApplicationCode = appCode; EnvironmentId = envId; EnvironmentName = envName;
            IsSystemAdmin = false; IsClientVisibleOnly = true; IpAddress = ip;
        }
    }
}
