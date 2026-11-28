namespace VanBan.Repositories;

public interface IStateRepository
{
    List<object?[]> ListSettings(string profile);
    List<object?[]> ListDrafts(string profile);
    int EnsureProfile(string profile);
    void Save(string profile, string key, string json, bool draft);
}
