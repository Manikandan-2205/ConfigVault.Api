namespace ConfigVault.Application.Abstractions.Security;

public interface IJwtTokenService
{
    IssuedJwt IssueAppToken(int apiClientId, string clientId, int applicationId, string applicationCode, int environmentId, string environmentName);
    IssuedJwt IssueDesktopUserToken(int userId, string userName, int applicationId, string applicationCode, int environmentId, string environmentName);
    IssuedJwt IssueAdminUserToken(int userId, string userName, bool isSystemAdmin, bool mfaEnabled);
    IssuedJwt IssueMfaChallengeToken(int userId, string userName);
    MfaChallengeClaims? ValidateMfaChallengeToken(string challengeToken);
}
