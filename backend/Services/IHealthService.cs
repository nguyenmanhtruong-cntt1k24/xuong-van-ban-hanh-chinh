using System.Text.Json.Nodes;

namespace VanBan.Services;

public interface IHealthService
{
    bool IsReady();
}
