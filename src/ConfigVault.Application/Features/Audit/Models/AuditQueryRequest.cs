namespace ConfigVault.Application.Features.Audit.Models;

public sealed record AuditQueryRequest(
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    string? ActorName = null,
    string? Action = null,
    int? ApplicationId = null,
    bool? Success = null,
    int Page = 1,
    int PageSize = 50);
