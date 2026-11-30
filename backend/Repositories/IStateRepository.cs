using VanBan.Entities;

namespace VanBan.Repositories;

public interface IStateRepository
{
    List<UserSetting> ListSettings(string profile);
    List<DocumentDraft> ListDrafts(string profile);
    int EnsureProfile(string profile);
    void Save(string profile, string key, string json, bool draft);
}
