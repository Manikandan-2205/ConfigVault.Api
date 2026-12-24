namespace ConfigVault.Domain.Entities;

public sealed class ApiClient
{
    public int ApiClientId { get; set; }
    public string ClientId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int ApplicationId { get; set; }
    public int EnvironmentId { get; set; }
    public byte[]? SecretHash { get; set; }
    public byte[]? SecretSalt { get; set; }
    public string? CertThumbprint { get; set; }
    public string? AllowedIps { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastUsedAt { get; set; }

    public Application Application { get; set; } = null!;
    public EnvironmentEntity Environment { get; set; } = null!;
}
