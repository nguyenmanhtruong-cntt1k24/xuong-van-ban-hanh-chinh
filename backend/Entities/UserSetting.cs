namespace VanBan.Entities;

public sealed class UserSetting
{
    public string ProfileHash { get; set; } = "";
    public string Key { get; set; } = "";
    public string ContentJson { get; set; } = "";
    public DateTime UpdatedAt { get; set; }
}
