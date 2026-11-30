namespace VanBan.Entities;

public sealed class DocumentDraft
{
    public string ProfileHash { get; set; } = "";
    public string TemplateId { get; set; } = "";
    public string ContentJson { get; set; } = "";
    public DateTime UpdatedAt { get; set; }
}
