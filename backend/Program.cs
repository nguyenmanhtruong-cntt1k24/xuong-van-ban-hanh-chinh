using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.HttpOverrides;
using System.Net;
using System.Text.Json;
using VanBan;
using VanBan.Repositories;
using VanBan.Services;

var builder = WebApplication.CreateBuilder(args);
var tunnel = TunnelOptions.Read(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddSingleton<IUnitOfWorkFactory, SqlUnitOfWorkFactory>();
builder.Services.AddSingleton<ILoginThrottleRepository, SqlLoginThrottleRepository>();
builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
builder.Services.AddScoped<IWorkspaceService, WorkspaceService>();
builder.Services.AddScoped<IAdministrationService, AdministrationService>();
builder.Services.AddScoped<IHealthService, HealthService>();
builder.Services.AddScoped<IAiService, AiService>();
builder.Services.AddScoped<IDocumentExportService, DocumentExportService>();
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

app.MapControllers();
app.Map("/api/{**path}", () => Results.Json(new { error = "Không tìm thấy API." }, statusCode: 404));
app.UseDefaultFiles(); app.UseStaticFiles(); app.MapFallbackToFile("index.html");
await app.RunAsync();

