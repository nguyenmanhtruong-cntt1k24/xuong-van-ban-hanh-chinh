namespace VanBan.Entities;

public sealed class LoginAttempt
{
    public string KeyHash { get; set; } = "";
    public int AttemptCount { get; set; }
    public DateTime StartedAt { get; set; }
}
