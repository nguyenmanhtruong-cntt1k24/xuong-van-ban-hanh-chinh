namespace VanBan.Repositories;

public interface IAuditRepository
{
    int Append(int actorId, string action, string target);
    List<object?[]> ListRecent();
}
