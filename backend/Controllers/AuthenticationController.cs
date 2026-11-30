using Microsoft.AspNetCore.Mvc;
using VanBan.Services;

namespace VanBan.Controllers;

[Route("api/auth")]
public sealed class AuthenticationController(IAuthenticationService service) : ControllerBase
{
    [HttpGet]
    public IResult Current() => Results.Json(service.Current(HttpContext));

    [HttpPost]
    public async Task<IResult> Execute()
    {
        var result = service.Execute(HttpContext, await ApiRequestBody.Read(HttpContext));
        if (result.CookieToken is not null) Auth.SetCookie(HttpContext, result.CookieToken);
        return Results.Json(result.Body, statusCode: result.StatusCode);
    }
}
