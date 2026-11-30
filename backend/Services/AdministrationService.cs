using System.Text.Json.Nodes;
using VanBan.Repositories;

namespace VanBan.Services;

public sealed class AdministrationService(IUnitOfWorkFactory units) : IAdministrationService
{
    public object Snapshot(HttpContext context)
    {
        using var db = units.Create();
        var result = Management.Snapshot(db, Auth.Current(db, context, editor: true));
        db.Commit();
        return result;
    }

    public JsonObject Update(HttpContext context, JsonObject data)
    {
        using var db = units.Create();
        var result = Management.Update(db, Auth.Current(db, context, editor: true), data);
        result["saved"] = true;
        db.Commit();
        return result;
    }
}
