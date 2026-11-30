using System.Text.Json.Nodes;

namespace VanBan.Services;

public interface IWorkspaceService
{
    object Snapshot(HttpContext context);
    object Save(HttpContext context, JsonObject data);
}
