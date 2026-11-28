namespace VanBan.Repositories;

public interface ICatalogRepository
{
    List<object?[]> ListTagNames();
    int EnsureUnit(string name);
    List<object?[]> ListTags();
    List<object?[]> ListActiveUnits();
    List<object?[]> LockTags();
    List<object?[]> LockUnits();
    object?[]? FindTagName(string name);
    object?[]? FindDuplicateUnit(string name, int exceptId);
    object?[]? InsertUnit(string name);
    int RenameUnit(string name, int id);
    int SoftDeleteUnit(int id);
    object?[]? FindDuplicateTag(string? name, int exceptId);
    int InsertTag(string? name);
    int RenameTag(string? name, int id);
    int DeleteTag(int id);
    List<object?[]> ListActiveUnitNames();
}
