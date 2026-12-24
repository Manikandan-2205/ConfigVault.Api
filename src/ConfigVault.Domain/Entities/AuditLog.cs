namespace ConfigVault.Domain.Entities;

public sealed class AuditLog
{
    public long AuditId { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    public string ActorType { get; set; } = string.Empty;
    public string ActorName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public int? ApplicationId { get; set; }
    public int? EnvironmentId { get; set; }
    public string? Target { get; set; }
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
    public string? CorrelationId { get; set; }
    public bool Success { get; set; }
}
