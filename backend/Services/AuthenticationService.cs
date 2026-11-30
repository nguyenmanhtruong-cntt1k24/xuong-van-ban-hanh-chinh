using System.Text.Json.Nodes;
using VanBan.Repositories;

namespace VanBan.Services;

public sealed record AuthenticationResult(object Body, int StatusCode = 200, string? CookieToken = null);

public sealed class AuthenticationService(IUnitOfWorkFactory units, ILoginThrottleRepository throttle) : IAuthenticationService
{
    public object Current(HttpContext context)
    {
        using var db = units.Create();
        var user = Auth.Current(db, context, false);
        db.Commit();
        return new { user = user.Public() };
    }

    public void RequireCurrent(HttpContext context)
    {
        using var db = units.Create();
        Auth.Current(db, context);
        db.Commit();
    }

    public AuthenticationResult Execute(HttpContext context, JsonObject data)
    {
        var action = data.String("action");
        var address = TunnelOptions.ClientAddress(context);
        // Charge login attempts independently before opening the main transaction.
        if (action == "register") Auth.Throttle(throttle, "register:" + address, 20, 60);
        if (action == "login")
        {
            Auth.Throttle(throttle, "ip:" + address, 30);
            Auth.Throttle(throttle, "name:" + Auth.Username(data.String("username")));
        }
        if (action == "password")
        {
            using var check = units.Create();
            var actor = Auth.Current(check, context);
            check.Commit();
            Auth.Throttle(throttle, "password:" + actor.Id);
        }
        using var db = units.Create();
        switch (action)
        {
            case "register":
                Auth.Register(db, data);
                db.Commit();
                return new(new { message = "Đăng ký thành công. Bạn có thể đăng nhập." }, 201);
            case "login":
                var result = Auth.Login(db, data);
                Auth.Logout(db, context);
                db.Commit();
                return new(new { user = result.User.Public() }, CookieToken: result.Token);
            case "logout":
                Auth.Logout(db, context);
                db.Commit();
                return new(new { ok = true }, CookieToken: "");
            case "password":
                var user = Auth.Current(db, context);
                Auth.ChangePassword(db, user, data);
                db.Commit();
                return new(new { ok = true }, CookieToken: "");
            default:
                throw new ApiError(400, "Thao tác đăng nhập không hợp lệ.");
        }
    }
}
