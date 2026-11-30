using System.Text.Json.Nodes;
using VanBan.Repositories;

namespace VanBan.Services;

public sealed class WorkspaceService(IUnitOfWorkFactory units) : IWorkspaceService
{
    public object Snapshot(HttpContext context)
    {
        using var db = units.Create();
        var result = Storage.Snapshot(db, Auth.Current(db, context));
        db.Commit();
        return result;
    }

    public object Save(HttpContext context, JsonObject data)
    {
        using var db = units.Create();
        var result = Storage.Save(db, Auth.Current(db, context), data);
        db.Commit();
        return result;
    }
}
