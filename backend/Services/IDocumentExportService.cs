using System.Text.Json.Nodes;

namespace VanBan.Services;

public interface IDocumentExportService
{
    byte[] Export(HttpContext context, JsonObject data);
}
