namespace VanBan.Entities;

public sealed class AuditEntry
{
    public int Id { get; set; }
    public int? AccountId { get; set; }
    public string Action { get; set; } = "";
    public string Target { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
