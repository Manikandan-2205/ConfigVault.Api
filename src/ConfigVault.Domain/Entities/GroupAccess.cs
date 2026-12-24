namespace ConfigVault.Domain.Entities;

public sealed class GroupAccess
{
    public int GroupId { get; set; }
    public int ApplicationId { get; set; }
    public int EnvironmentId { get; set; }
    public string Role { get; set; } = string.Empty;

    public Group Group { get; set; } = null!;
    public Application Application { get; set; } = null!;
    public EnvironmentEntity Environment { get; set; } = null!;
}
