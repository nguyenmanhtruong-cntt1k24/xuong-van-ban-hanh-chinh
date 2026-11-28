using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace VanBan;

// A server-side Vercel proxy signs access with a private token. A raw rewrite
// must never embed it in browser-visible assets, URLs or response headers.
public sealed class TunnelOptions
{
    const string ValidatedKey = "VanBan.TrustedTunnel";
    const string ClientKey = "VanBan.TrustedClientAddress";
    public bool Enabled { get; private init; }
    byte[] Secret { get; init; } = [];
    string Host { get; init; } = "";
    HashSet<string> PublicOrigins { get; init; } = [];
    public static TunnelOptions Read(IConfiguration config)
    {
        if (!config.GetValue<bool>("Tunnel:Enabled")) return new TunnelOptions();
        var secret = config["Tunnel:Secret"] ?? "";
        var host = config["Tunnel:Host"] ?? "";
        var origins = config.GetSection("Tunnel:PublicOrigins").Get<string[]>() ?? [];
        if (secret.Length is < 32 or > 256 || !secret.All(c => c is >= '!' and <= '~') || !host.StartsWith("localhost:", StringComparison.Ordinal) || !int.TryParse(host[10..], out var port) || port is < 1024 or > 65535 || origins.Length == 0)
            throw new InvalidOperationException("Cấu hình tunnel chưa đầy đủ hoặc không hợp lệ.");
        foreach (var origin in origins)
            if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.UserInfo.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0 || uri.AbsolutePath != "/" || origin.EndsWith('/') || uri.IsLoopback)
                throw new InvalidOperationException("Tunnel cần danh sách HTTPS origin chính xác, không kèm đường dẫn.");
        return new TunnelOptions { Enabled = true, Secret = Encoding.UTF8.GetBytes(secret), Host = host, PublicOrigins = new HashSet<string>(origins, StringComparer.OrdinalIgnoreCase) };
    }
    public void Validate(HttpContext context)
    {
        var supplied = context.Request.Headers["X-Local-Backend-Token"];
        var origins = context.Request.Headers.Origin;
        if (context.Connection.RemoteIpAddress is not { } peer || !IPAddress.IsLoopback(peer)
            || !string.Equals(context.Request.Host.Value, Host, StringComparison.OrdinalIgnoreCase)
            || supplied.Count != 1 || supplied[0] is not { } value || value.Length > 256
            || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(value), Secret)
            || origins.Count != 1 || origins[0] is not { } origin || !PublicOrigins.Contains(origin))
            throw new ApiError(403, "Không được phép truy cập máy chủ dữ liệu.");
        context.Items[ValidatedKey] = true;
        var client = context.Request.Headers["X-VanBan-Client-IP"];
        if (client.Count > 0)
        {
            if (client.Count != 1 || !IPAddress.TryParse(client[0], out var address)) throw new ApiError(403, "Địa chỉ truy cập không hợp lệ.");
            context.Items[ClientKey] = address.ToString();
        }
    }
    public static bool IsValidated(HttpContext context) => context.Items.TryGetValue(ValidatedKey, out var value) && value is true;
    public static string ClientAddress(HttpContext context) => IsValidated(context) && context.Items.TryGetValue(ClientKey, out var value) && value is string address ? address : context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
