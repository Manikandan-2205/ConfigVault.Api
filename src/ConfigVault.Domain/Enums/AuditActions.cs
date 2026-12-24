namespace ConfigVault.Domain.Enums;

public static class AuditActions
{
    public const string AppTokenIssued = "APP_TOKEN_ISSUED";
    public const string AppTokenDenied = "APP_TOKEN_DENIED";
    public const string WindowsLoginSucceeded = "WINDOWS_LOGIN_SUCCEEDED";
    public const string WindowsLoginDenied = "WINDOWS_LOGIN_DENIED";
    public const string AdminLoginSucceeded = "ADMIN_LOGIN_SUCCEEDED";
    public const string AdminLoginFailed = "ADMIN_LOGIN_FAILED";
    public const string AdminAccountLocked = "ADMIN_ACCOUNT_LOCKED";
    public const string AdminMfaChallengeIssued = "ADMIN_MFA_CHALLENGE";
    public const string AdminMfaVerified = "ADMIN_MFA_VERIFIED";
    public const string AdminMfaFailed = "ADMIN_MFA_FAILED";
    public const string AdminMfaEnabled = "ADMIN_MFA_ENABLED";
    public const string PasswordChanged = "PASSWORD_CHANGED";

    public const string ConfigRead = "CONFIG_READ";
    public const string ConfigReadDenied = "CONFIG_READ_DENIED";

    public const string ApplicationCreated = "APPLICATION_CREATED";
    public const string ApplicationUpdated = "APPLICATION_UPDATED";
    public const string ApplicationKeyRotated = "APPLICATION_KEY_ROTATED";

    public const string SettingCreated = "SETTING_CREATED";
    public const string SettingUpdated = "SETTING_UPDATED";
    public const string SettingRevealed = "SETTING_REVEALED";
    public const string SettingRolledBack = "SETTING_ROLLED_BACK";

    public const string ApiClientCreated = "API_CLIENT_CREATED";
    public const string ApiClientUpdated = "API_CLIENT_UPDATED";
    public const string ApiClientSecretRotated = "API_CLIENT_SECRET_ROTATED";

    public const string UserCreated = "USER_CREATED";
    public const string UserUpdated = "USER_UPDATED";
    public const string UserUnlocked = "USER_UNLOCKED";
    public const string UserPasswordReset = "USER_PASSWORD_RESET";
    public const string UserMfaReset = "USER_MFA_RESET";

    public const string GroupCreated = "GROUP_CREATED";
    public const string GroupUpdated = "GROUP_UPDATED";
    public const string GroupMemberAdded = "GROUP_MEMBER_ADDED";
    public const string GroupMemberRemoved = "GROUP_MEMBER_REMOVED";
    public const string GroupAccessSet = "GROUP_ACCESS_SET";
    public const string GroupAccessRemoved = "GROUP_ACCESS_REMOVED";
}
