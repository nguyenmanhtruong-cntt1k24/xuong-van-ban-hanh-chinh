using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.HttpOverrides;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using VanBan;

var builder = WebApplication.CreateBuilder(args);
var tunnel = TunnelOptions.Read(builder.Configuration);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 2_000_000);
builder.Services.AddHttpClient("ai", client => client.Timeout = TimeSpan.FromSeconds(120));
// Forwarded headers are disabled unless exact reverse-proxy IPs are configured.
var trustedProxies = builder.Configuration.GetSection("ReverseProxy:KnownProxies").Get<string[]>() ?? [];
if (!tunnel.Enabled && trustedProxies.Length > 0) builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    options.KnownProxies.Clear(); options.KnownIPNetworks.Clear();
    foreach (var proxy in trustedProxies) options.KnownProxies.Add(IPAddress.Parse(proxy));
});
var app = builder.Build();
if (await Maintenance.Run(args, app.Configuration)) return;
if (!tunnel.Enabled && trustedProxies.Length > 0) app.UseForwardedHeaders();

app.Use(async (context, next) =>
{
    if (!context.Request.Path.StartsWithSegments("/api")) { if (tunnel.Enabled) { context.Response.StatusCode = 404; return; } await next(); return; }
    context.Response.Headers.CacheControl = "no-store";
    context.Response.Headers.XContentTypeOptions = "nosniff";
    try
    {
        if (tunnel.Enabled) tunnel.Validate(context);
        if (context.Request.Method == "POST")
        {
            var origin = context.Request.Headers.Origin.ToString();
            if (origin.Length > 0)
            {
                var own = context.Request.Scheme + "://" + context.Request.Host;
                var dev = app.Environment.IsDevelopment() && new[] { "http://localhost:5173", "http://127.0.0.1:5173", "http://localhost:4173", "http://127.0.0.1:4173" }.Contains(origin);
                if (!string.Equals(origin, own, StringComparison.OrdinalIgnoreCase) && !dev && !TunnelOptions.IsValidated(context)) throw new ApiError(403, "Không được phép gửi yêu cầu từ nguồn này.");
            }
            if (!context.Request.HasJsonContentType()) throw new ApiError(400, "Yêu cầu dữ liệu JSON.");
        }
        await next();
    }
    catch (ApiError error) { context.Response.StatusCode = error.Status; await context.Response.WriteAsJsonAsync(new { error = error.Message }); }
    catch (BadHttpRequestException) { context.Response.StatusCode = 400; await context.Response.WriteAsJsonAsync(new { error = "Dữ liệu quá lớn hoặc không hợp lệ." }); }
    catch (JsonException) { context.Response.StatusCode = 400; await context.Response.WriteAsJsonAsync(new { error = "Yêu cầu một đối tượng JSON hợp lệ." }); }
    catch (SqlException error) { app.Logger.LogWarning("SQL Server operation failed with code {SqlErrorNumber}", error.Number); context.Response.StatusCode = 503; await context.Response.WriteAsJsonAsync(new { error = "Không truy cập được cơ sở dữ liệu. Kiểm tra cấu hình và kết nối." }); }
    catch (Exception error) when (error is InvalidOperationException or InvalidCastException or FormatException or ArgumentException) { context.Response.StatusCode = 400; await context.Response.WriteAsJsonAsync(new { error = "Dữ liệu không đúng định dạng." }); }
    catch (Exception) { context.Response.StatusCode = 500; await context.Response.WriteAsJsonAsync(new { error = "Máy chủ gặp lỗi. Hãy thử lại." }); }
});

app.MapGet("/api/health", (IConfiguration config) =>
{
    try
    {
        using var db = new Db(config);
        foreach (var table in new[] { "TaiKhoan", "PhienDangNhap", "GioiHanDangNhap", "MauVanBan", "BanNhap", "ThietLapNguoiDung", "HoSoTrinhDuyet", "The", "DonVi", "PhienBanMau", "NhatKyQuanTri", "NangCapUngDung" }) db.Rows($"SELECT TOP(0) * FROM dbo.{table}");
        db.Commit(); return Results.Json(new { status = "ready", database = "connected", engine = "sqlserver" });
    }
    catch (Exception error) when (error is SqlException or ApiError) { return Results.Json(new { status = "unavailable", database = "disconnected", engine = "sqlserver" }, statusCode: 503); }
});
app.MapGet("/api/auth", (HttpContext context, IConfiguration config) => { using var db = new Db(config); var user = Auth.Current(db, context, false); db.Commit(); return Results.Json(new { user = user.Public() }); });
app.MapPost("/api/auth", async (HttpContext context, IConfiguration config) =>
{
    var data = await Read(context); var action = data.String("action"); var address = TunnelOptions.ClientAddress(context);
    if (action == "register") Auth.Throttle(config, "register:" + address, 20, 60);
    if (action == "login") { Auth.Throttle(config, "ip:" + address, 30); Auth.Throttle(config, "name:" + Auth.Username(data.String("username"))); }
    if (action == "password") { using var check = new Db(config); var actor = Auth.Current(check, context); check.Commit(); Auth.Throttle(config, "password:" + actor.Id); }
    using var db = new Db(config);
    if (action == "register") { Auth.Register(db, data); db.Commit(); return Results.Json(new { message = "Đăng ký thành công. Bạn có thể đăng nhập." }, statusCode: 201); }
    if (action == "login") { var result = Auth.Login(db, data); Auth.Logout(db, context); db.Commit(); Auth.SetCookie(context, result.Token); return Results.Json(new { user = result.User.Public() }); }
    if (action == "logout") { Auth.Logout(db, context); db.Commit(); Auth.SetCookie(context, ""); return Results.Json(new { ok = true }); }
    if (action == "password") { var user = Auth.Current(db, context); Auth.ChangePassword(db, user, data); db.Commit(); Auth.SetCookie(context, ""); return Results.Json(new { ok = true }); }
    throw new ApiError(400, "Thao tác đăng nhập không hợp lệ.");
});
app.MapGet("/api/data", (HttpContext context, IConfiguration config) => { using var db = new Db(config); var result = Storage.Snapshot(db, Auth.Current(db, context)); db.Commit(); return Results.Json(result); });
app.MapPost("/api/data", async (HttpContext context, IConfiguration config) => { var data = await Read(context); using var db = new Db(config); var result = Storage.Save(db, Auth.Current(db, context), data); db.Commit(); return Results.Json(result); });
app.MapGet("/api/admin", (HttpContext context, IConfiguration config) => { using var db = new Db(config); var result = Management.Snapshot(db, Auth.Current(db, context, editor: true)); db.Commit(); return Results.Json(result); });
app.MapPost("/api/admin", async (HttpContext context, IConfiguration config) => { var data = await Read(context); using var db = new Db(config); var result = Management.Update(db, Auth.Current(db, context, editor: true), data); result["saved"] = true; db.Commit(); return Results.Json(result); });
app.MapPost("/api/export", async (HttpContext context, IConfiguration config) => { var data = await Read(context); using (var db = new Db(config)) { Auth.Current(db, context); db.Commit(); } return Results.File(WordExport.Make(data), "application/vnd.openxmlformats-officedocument.wordprocessingml.document", "van-ban.docx"); });
app.MapPost("/api/ai", async (HttpContext context, IConfiguration config, IHttpClientFactory clients) =>
{
    var data = await Read(context); using (var db = new Db(config)) { Auth.Current(db, context); db.Commit(); }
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
        using var response = await clients.CreateClient("ai").SendAsync(request, context.RequestAborted);
        if (!response.IsSuccessStatusCode) throw new ApiError(400, (int)response.StatusCode switch { 401 => "API key không hợp lệ.", 403 => "Tài khoản không có quyền truy cập model.", 429 => "Đã hết hạn mức hoặc gửi quá nhiều yêu cầu.", _ => "Nhà cung cấp AI trả lỗi. Kiểm tra tên model và tài khoản." });
        var result = await response.Content.ReadFromJsonAsync<JsonObject>(context.RequestAborted); var text = result?["choices"]?[0]?["message"]?["content"]?.GetValue<string>(); J.Require(!string.IsNullOrWhiteSpace(text), "AI không trả về nội dung văn bản."); return Results.Json(new { text });
    }
    catch (HttpRequestException) { throw new ApiError(400, "Không kết nối được AI. Kiểm tra Internet và thử lại."); }
    catch (TaskCanceledException) { throw new ApiError(400, "Kết nối AI hết thời gian chờ. Hãy thử lại."); }
});
app.Map("/api/{**path}", () => Results.Json(new { error = "Không tìm thấy API." }, statusCode: 404));
app.UseDefaultFiles(); app.UseStaticFiles(); app.MapFallbackToFile("index.html");
await app.RunAsync();

static async Task<JsonObject> Read(HttpContext context)
{
    // Stream limit also covers requests without Content-Length.
    using var memory = new MemoryStream(); var buffer = new byte[8192]; int count;
    while ((count = await context.Request.Body.ReadAsync(buffer, context.RequestAborted)) > 0) { if (memory.Length + count > 2_000_000) throw new ApiError(400, "Dữ liệu quá lớn."); memory.Write(buffer, 0, count); }
    if (memory.Length == 0) throw new ApiError(400, "Dữ liệu rỗng.");
    return JsonNode.Parse(memory.ToArray()) as JsonObject ?? throw new ApiError(400, "Yêu cầu một đối tượng JSON.");
}
