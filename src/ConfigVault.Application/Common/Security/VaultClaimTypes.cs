namespace ConfigVault.Application.Common.Security;

public static class VaultClaimTypes
{
    public const string ActorType = "actor_type";
    public const string Name = "name";
    public const string Role = "role";
    public const string ApiClientId = "api_client_id";
    public const string ClientId = "client_id";
    public const string UserId = "uid";
    public const string ApplicationId = "app_id";
    public const string ApplicationCode = "app_code";
    public const string EnvironmentId = "env_id";
    public const string EnvironmentName = "env_name";
    public const string IsSystemAdmin = "is_sysadmin";
    public const string MfaEnabled = "mfa_enabled";
    public const string ClientVisibleOnly = "client_visible_only";
    public const string TokenPurpose = "purpose";
    public const string PurposeAccess = "access";
    public const string PurposeMfaVerify = "mfa_verify";
}
