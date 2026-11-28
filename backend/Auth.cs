using VanBan.Repositories;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace VanBan;

public sealed record Account(int Id, string Username, string Name, string Role, bool Active, string Profile)
{
    public object Public() => new { id = Id, username = Username, name = Name, role = Role, active = Active };
}

public static partial class Auth
{
    public const string Cookie = "xuong_phien";
    [GeneratedRegex("^[a-zA-Z0-9_.-]{3,50}$", RegexOptions.CultureInvariant)] private static partial Regex LoginPattern();
    [GeneratedRegex("^[a-f0-9]{64}$", RegexOptions.CultureInvariant)] private static partial Regex TokenPattern();
    public static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    public static string Random() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
    public static string Username(string value) { J.Require(LoginPattern().IsMatch(value), "Tên đăng nhập gồm 3–50 chữ không dấu, số hoặc dấu _ . -"); return value.ToLowerInvariant(); }
    public static string PasswordHash(string password)
    {
        J.Require(password.Length is >= 10 and <= 128, "Mật khẩu cần từ 10 đến 128 ký tự.");
        var salt = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
        return $"pbkdf2_sha256$600000${salt}${Convert.ToHexStringLower(Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), Encoding.UTF8.GetBytes(salt), 600000, HashAlgorithmName.SHA256, 32))}";
    }
    public static bool Matches(string password, string encoded)
    {
        try
        {
            var parts = encoded.Split('$');
            if (password.Length > 128 || parts.Length != 4 || parts[0] != "pbkdf2_sha256" || !int.TryParse(parts[1], out var count) || count is < 10000 or > 2000000) return false;
            var actual = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), Encoding.UTF8.GetBytes(parts[2]), count, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(actual, Convert.FromHexString(parts[3]));
        }
        catch (FormatException) { return false; }
    }
    public static Account From(object?[] row) => new(Db.Int(row[0]), (string)row[1]!, (string)row[2]!, (string)row[3]!, Db.Bool(row[4]), (string)row[5]!);
    public static string? Token(HttpContext context) => context.Request.Cookies.TryGetValue(Cookie, out var token) && TokenPattern().IsMatch(token) ? Hash(token) : null;
    public static Account Current(IUnitOfWork db, HttpContext context, bool accountHeader = true, bool editor = false)
    {
        var hash = Token(context) ?? throw new ApiError(401, "Vui lòng đăng nhập để sử dụng.");
        var row = db.Accounts.FindSessionAccount(hash);
        if (row is null) throw new ApiError(401, "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.");
        var user = From(row);
        if (accountHeader && context.Request.Headers["X-Account-ID"].ToString() != user.Id.ToString()) throw new ApiError(401, "Tài khoản trên trình duyệt đã thay đổi. Vui lòng tải lại trang.");
        if (editor) Check(db, user);
        return user;
    }
    public static string Check(IUnitOfWork db, Account user, bool admin = false)
    {
        var row = db.Accounts.LockRole(user.Id);
        if (row is null || !Db.Bool(row[1]) || (admin ? (string)row[0]! != "quantri" : (string)row[0]! is not ("quantri" or "bientap"))) throw new ApiError(403, "Bạn không có quyền thực hiện thao tác này.");
        return (string)row[0]!;
    }
    public static void Throttle(ILoginThrottleRepository throttle, string key, int limit = 10, int minutes = 15)
    {
        if (!throttle.TryCharge(Hash(key), limit, minutes))
            throw new ApiError(429, "Bạn đã thử quá nhiều lần. Vui lòng thử lại sau ít phút.");
    }
    public static Account Register(IUnitOfWork db, JsonObject data, string role = "nguoidung", bool active = true)
    {
        var name = J.Text(data, "name", 120); var login = Username(data.String("username")); var encoded = PasswordHash(data.String("password")); var profile = Random();
        J.Require(db.Accounts.LockUsername(login) is null, "Tên đăng nhập đã được sử dụng.");
        db.Accounts.InsertProfile(profile);
        var id = Db.Int(db.Accounts.InsertAccount(login, name, encoded, role, profile, active)![0]);
        return new Account(id, login, name, role, active, profile);
    }
    public static (Account User, string Token) Login(IUnitOfWork db, JsonObject data)
    {
        var login = Username(data.String("username"));
        var row = db.Accounts.FindLogin(login);
        var valid = Matches(data.String("password"), row is null ? "pbkdf2_sha256$600000$dummy$" + new string('0', 64) : (string)row[6]!);
        if (row is null || !valid || !Db.Bool(row[4])) throw new ApiError(401, "Tên đăng nhập hoặc mật khẩu không đúng, hoặc tài khoản đã bị khóa.");
        var token = Random();
        db.Accounts.InsertSession(Hash(token), row[0]);
        db.Accounts.ResetLoginAttempts(Hash("name:" + login));
        return (From(row), token);
    }
    public static void Logout(IUnitOfWork db, HttpContext context)
    {
        if (Token(context) is { } hash) db.Accounts.RevokeSession(hash);
    }
    public static void ChangePassword(IUnitOfWork db, Account user, JsonObject data)
    {
        var encoded = PasswordHash(data.String("password"));
        var row = db.Accounts.LockPassword(user.Id);
        J.Require(row is not null && Matches(data.String("currentPassword"), (string)row[0]!), "Mật khẩu hiện tại không đúng.");
        db.Accounts.UpdatePassword(encoded, user.Id);
        db.Accounts.RevokeAccountSessions(user.Id);
    }
    public static void SetCookie(HttpContext context, string token) => context.Response.Cookies.Append(Cookie, token, new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Strict, Secure = context.Request.IsHttps || TunnelOptions.IsValidated(context), Path = "/", MaxAge = token.Length > 0 ? TimeSpan.FromDays(7) : TimeSpan.Zero });
}
