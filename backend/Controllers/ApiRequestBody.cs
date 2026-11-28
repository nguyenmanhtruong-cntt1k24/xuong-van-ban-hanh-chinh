using System.Text.Json.Nodes;

namespace VanBan.Controllers;

internal static class ApiRequestBody
{
    public static async Task<JsonObject> Read(HttpContext context)
    {
        // Stream limit also covers requests without Content-Length.
        using var memory = new MemoryStream();
        var buffer = new byte[8192];
        int count;
        while ((count = await context.Request.Body.ReadAsync(buffer, context.RequestAborted)) > 0)
        {
            if (memory.Length + count > 2_000_000) throw new ApiError(400, "Dữ liệu quá lớn.");
            memory.Write(buffer, 0, count);
        }
        if (memory.Length == 0) throw new ApiError(400, "Dữ liệu rỗng.");
        return JsonNode.Parse(memory.ToArray()) as JsonObject
            ?? throw new ApiError(400, "Yêu cầu một đối tượng JSON.");
    }
}
