using VanBan.Entities;

namespace VanBan.Repositories;

public interface IAuditRepository
{
    int Append(int actorId, string action, string target);
    List<AuditActivity> ListRecent();
}

public sealed record AuditActivity(AuditEntry Entry, string? ActorName);
