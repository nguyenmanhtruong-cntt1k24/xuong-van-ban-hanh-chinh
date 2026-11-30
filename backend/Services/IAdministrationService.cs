using System.Text.Json.Nodes;

namespace VanBan.Services;

public interface IAdministrationService
{
    object Snapshot(HttpContext context);
    JsonObject Update(HttpContext context, JsonObject data);
}
