namespace VanBan.Repositories;

public interface IAccountsRepository
{
    List<object?[]> ListActive();
    object?[]? LockId(int accountId);
    int SoftDelete(int accountId);
    int UpdateRole(string role, bool active, int accountId);
    object?[]? FindDuplicateUsername(string username, int exceptId);
    int Update(string username, string name, string role, bool active, int accountId);
    object?[]? FindSessionAccount(string tokenHash);
    object?[]? LockRole(int accountId);
    object?[]? LockUsername(string username);
    int InsertProfile(string profile);
    object?[]? InsertAccount(string username, string name, string passwordHash, string role, string profile, bool active);
    object?[]? FindLogin(string username);
    int InsertSession(string tokenHash, object? accountId);
    int ResetLoginAttempts(string hash);
    int RevokeSession(string tokenHash);
    object?[]? LockPassword(int accountId);
    int UpdatePassword(string passwordHash, int accountId);
    int RevokeAccountSessions(int accountId);
}
