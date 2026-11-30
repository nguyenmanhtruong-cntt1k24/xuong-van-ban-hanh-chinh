using System.Net.Http.Headers;
using System.Text.Json.Nodes;

namespace VanBan.Services;

public sealed class AiService(IAuthenticationService authentication, IHttpClientFactory clients) : IAiService
{
    public async Task<string> Generate(HttpContext context, JsonObject data, CancellationToken cancellationToken)
    {
        authentication.RequireCurrent(context);
        var key = data.String("key").Trim(); var model = data.String("model").Trim(); var provider = data.String("provider");
        var endpoint = provider switch { "openai" => "https://api.openai.com/v1/chat/completions", "gemini" => "https://generativelanguage.googleapis.com/v1beta/openai/chat/completions", _ => "" };
        J.Require(key.Length > 0 && model.Length > 0 && endpoint.Length > 0, "Hãy nhập API key, tên model và chọn nhà cung cấp.");
        J.Require(key.Length <= 2000 && model.Length <= 200 && !key.Contains('\r') && !key.Contains('\n'), "API key hoặc model không hợp lệ.");
        var mode = data.String("mode", "generate"); J.Require(mode is "generate" or "review", "Chế độ AI không hợp lệ.");
        var task = mode == "generate" ? "Soạn văn bản hoàn chỉnh dựa trên yêu cầu và mẫu. Chỉ trả nội dung văn bản." : "Rà soát bản thảo: nêu rõ vị trí, vấn đề và đề xuất sửa. Phân biệt nhận xét về nội dung với thể thức; không khẳng định tuân thủ pháp luật khi chưa đủ căn cứ.";
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint); request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        request.Content = JsonContent.Create(new { model, messages = new[] { new { role = "system", content = "Bạn là trợ lý soạn văn bản hành chính bằng tiếng Việt. Không tự bịa căn cứ pháp lý, số hiệu, dữ kiện. Giữ chỗ trống cho thông tin thiếu. " + task }, new { role = "user", content = data.String("prompt") } } });
        try
        {
            using var response = await clients.CreateClient("ai").SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode) throw new ApiError(400, (int)response.StatusCode switch { 401 => "API key không hợp lệ.", 403 => "Tài khoản không có quyền truy cập model.", 429 => "Đã hết hạn mức hoặc gửi quá nhiều yêu cầu.", _ => "Nhà cung cấp AI trả lỗi. Kiểm tra tên model và tài khoản." });
            var result = await response.Content.ReadFromJsonAsync<JsonObject>(cancellationToken); var text = result?["choices"]?[0]?["message"]?["content"]?.GetValue<string>(); J.Require(!string.IsNullOrWhiteSpace(text), "AI không trả về nội dung văn bản."); return text!;
        }
        catch (HttpRequestException) { throw new ApiError(400, "Không kết nối được AI. Kiểm tra Internet và thử lại."); }
        catch (TaskCanceledException) { throw new ApiError(400, "Kết nối AI hết thời gian chờ. Hãy thử lại."); }
    }
}
