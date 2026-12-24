namespace ConfigVault.Domain.Enums;

public static class SettingValueTypes
{
    public const string String = "string";
    public const string Int = "int";
    public const string Bool = "bool";
    public const string Json = "json";
    public const string Url = "url";
    public const string Secret = "secret";

    public static readonly HashSet<string> All = new(StringComparer.OrdinalIgnoreCase)
    {
        String, Int, Bool, Json, Url, Secret
    };
}
