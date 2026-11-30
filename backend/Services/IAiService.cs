using System.Text.Json.Nodes;

namespace VanBan.Services;

public interface IAiService
{
    Task<string> Generate(HttpContext context, JsonObject data, CancellationToken cancellationToken);
}
