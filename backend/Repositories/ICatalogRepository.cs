using VanBan.Entities;

namespace VanBan.Repositories;

public interface ICatalogRepository
{
    List<string> ListTagNames();
    int EnsureUnit(string name);
    List<Tag> ListTags();
    List<OrganizationalUnit> ListActiveUnits();
    List<Tag> LockTags();
    List<OrganizationalUnit> LockUnits();
    string? FindTagName(string name);
    int? FindDuplicateUnit(string name, int exceptId);
    int InsertUnit(string name);
    int RenameUnit(string name, int id);
    int SoftDeleteUnit(int id);
    int? FindDuplicateTag(string? name, int exceptId);
    int InsertTag(string? name);
    int RenameTag(string? name, int id);
    int DeleteTag(int id);
    List<string> ListActiveUnitNames();
}
