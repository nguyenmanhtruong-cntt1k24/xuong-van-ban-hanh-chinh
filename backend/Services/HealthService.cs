using Microsoft.Data.SqlClient;
using VanBan.Repositories;

namespace VanBan.Services;

public sealed class HealthService(IUnitOfWorkFactory units) : IHealthService
{
    public bool IsReady()
    {
        try
        {
            using var db = units.Create();
            db.CheckSchema();
            db.Commit();
            return true;
        }
        catch (Exception error) when (error is SqlException or ApiError)
        {
            return false;
        }
    }
}
