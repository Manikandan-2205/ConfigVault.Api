namespace ConfigVault.Application.Abstractions.Security;

public interface ICurrentUserService
{
    bool IsAuthenticated { get; }
    string ActorType { get; }
    string ActorName { get; }
    int? UserId { get; }
    int? ApiClientId { get; }
    string? ClientId { get; }
    int? ApplicationId { get; }
    string? ApplicationCode { get; }
    int? EnvironmentId { get; }
    string? EnvironmentName { get; }
    bool IsSystemAdmin { get; }
    bool IsClientVisibleOnly { get; }
    string? TokenPurpose { get; }
    string? IpAddress { get; }
    string? CorrelationId { get; }
}
