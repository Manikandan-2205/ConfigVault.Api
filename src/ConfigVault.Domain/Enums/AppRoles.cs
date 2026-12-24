namespace ConfigVault.Domain.Enums;

public static class AppRoles
{
    public const string Viewer = "Viewer";
    public const string Editor = "Editor";
    public const string Admin = "Admin";

    public static readonly string[] All = [Viewer, Editor, Admin];

    public static bool TryParse(string? value, out AppRole role)
    {
        switch (value?.Trim())
        {
            case Viewer:
                role = AppRole.Viewer;
                return true;
            case Editor:
                role = AppRole.Editor;
                return true;
            case Admin:
                role = AppRole.Admin;
                return true;
            default:
                role = AppRole.None;
                return false;
        }
    }

    public static AppRole Parse(string? value) =>
        TryParse(value, out var role) ? role : AppRole.None;

    public static string ToDbString(this AppRole role) => role switch
    {
        AppRole.Viewer => Viewer,
        AppRole.Editor => Editor,
        AppRole.Admin => Admin,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Unsupported role.")
    };
}
