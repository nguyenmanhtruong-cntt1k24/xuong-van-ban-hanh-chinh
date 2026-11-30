using VanBan.Entities;

namespace VanBan.Repositories;

public interface IAccountsRepository
{
    List<UserAccount> ListActive();
    int? LockId(int accountId);
    int SoftDelete(int accountId);
    int UpdateRole(string role, bool active, int accountId);
    int? FindDuplicateUsername(string username, int exceptId);
    int Update(string username, string name, string role, bool active, int accountId);
    UserAccount? FindSessionAccount(string tokenHash);
    UserAccount? LockRole(int accountId);
    int? LockUsername(string username);
    int InsertProfile(string profile);
    int InsertAccount(string username, string name, string passwordHash, string role, string profile, bool active);
    UserAccount? FindLogin(string username);
    int InsertSession(string tokenHash, int accountId);
    int ResetLoginAttempts(string hash);
    int RevokeSession(string tokenHash);
    UserAccount? LockPassword(int accountId);
    int UpdatePassword(string passwordHash, int accountId);
    int RevokeAccountSessions(int accountId);
}
