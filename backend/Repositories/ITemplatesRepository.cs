namespace VanBan.Repositories;

public interface ITemplatesRepository
{
    List<object?[]> ListForExport();
    int InsertImported(string id, string category, string title, string json, int order, bool active, bool deleted);
    int RecordBaseline(string id);
    int RecordVersion(int actorId, string action, string id);
    List<object?[]> ListManaged();
    object?[]? LockTemplate(string id);
    int Update(string title, string category, string json, bool active, bool deleted, string id);
    List<object?[]> ListHistory(string id);
    object?[]? LockId(string id);
    int Insert(string id, string category, string title, string json, bool active);
    object?[]? FindVersion(string id, int version);
    List<object?[]> LockAll();
    List<object?[]> ListPublished();
    object?[]? FindPublishedId(string id);
    List<object?[]> ListIds();
}
