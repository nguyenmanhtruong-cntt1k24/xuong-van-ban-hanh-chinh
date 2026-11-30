using Microsoft.AspNetCore.Mvc;
using VanBan.Services;

namespace VanBan.Controllers;

[Route("api/data")]
public sealed class WorkspaceController(IWorkspaceService service) : ControllerBase
{
    [HttpGet]
    public IResult Snapshot() => Results.Json(service.Snapshot(HttpContext));

    [HttpPost]
    public async Task<IResult> Save() => Results.Json(service.Save(HttpContext, await ApiRequestBody.Read(HttpContext)));
}
