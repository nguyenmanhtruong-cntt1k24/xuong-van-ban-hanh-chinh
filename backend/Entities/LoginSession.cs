namespace VanBan.Entities;

public sealed class LoginSession
{
    public string TokenHash { get; set; } = "";
    public int AccountId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool IsRevoked { get; set; }
}
