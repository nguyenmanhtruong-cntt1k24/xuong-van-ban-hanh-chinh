using Microsoft.AspNetCore.Mvc;
using VanBan.Services;

namespace VanBan.Controllers;

[Route("api/admin")]
public sealed class AdministrationController(IAdministrationService service) : ControllerBase
{
    [HttpGet]
    public IResult Snapshot() => Results.Json(service.Snapshot(HttpContext));

    [HttpPost]
    public async Task<IResult> Update() => Results.Json(service.Update(HttpContext, await ApiRequestBody.Read(HttpContext)));
}
