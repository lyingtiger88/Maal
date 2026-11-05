using SQLite;

namespace AdvancedShoppingApp.Models;

[Table("AppSettings")]
public sealed class AppSetting
{
    [PrimaryKey]
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

[Table("LocalAccounts")]
public sealed class LocalAccount
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    [Indexed(Unique = true)]
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string PasswordSalt { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
}
