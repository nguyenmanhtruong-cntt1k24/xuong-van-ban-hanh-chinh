using VanBan.Entities;

namespace VanBan.Repositories;

public interface ITemplatesRepository
{
    List<DocumentTemplate> ListForExport();
    int InsertImported(string id, string category, string title, string json, int order, bool active, bool deleted);
    int RecordBaseline(string id);
    int RecordVersion(int actorId, string action, string id);
    List<DocumentTemplate> ListManaged();
    DocumentTemplate? LockTemplate(string id);
    int Update(string title, string category, string json, bool active, bool deleted, string id);
    List<TemplateHistoryEntry> ListHistory(string id);
    string? LockId(string id);
    int Insert(string id, string category, string title, string json, bool active);
    TemplateVersion? FindVersion(string id, int version);
    List<DocumentTemplate> LockAll();
    List<DocumentTemplate> ListPublished();
    string? FindPublishedId(string id);
    List<string> ListIds();
}

public sealed record TemplateHistoryEntry(TemplateVersion Version, string? ActorName);
