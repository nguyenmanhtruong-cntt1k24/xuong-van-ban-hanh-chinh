using System.Text.Json.Nodes;

namespace VanBan.Services;

public sealed class DocumentExportService(AuthenticationService authentication)
{
    public byte[] Export(HttpContext context, JsonObject data)
    {
        authentication.RequireCurrent(context);
        return WordExport.Make(data);
    }
}
