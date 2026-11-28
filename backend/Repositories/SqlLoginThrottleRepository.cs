using Microsoft.Data.SqlClient;
using System.Security.Cryptography;

namespace VanBan.Repositories;

public sealed class SqlLoginThrottleRepository(IConfiguration configuration) : ILoginThrottleRepository
{
    public bool TryCharge(string keyHash, int limit, int minutes)
    {
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                using var db = new Db(configuration);
                // char(64) matches the primary key and prevents widened lock scans.
                var row = db.Row("SELECT SoLan,CASE WHEN BatDau>DATEADD(minute,@p0,SYSUTCDATETIME()) THEN 1 ELSE 0 END FROM dbo.GioiHanDangNhap WITH (UPDLOCK,HOLDLOCK) WHERE MaGioiHan=@p1", -minutes, Db.HashParameter(keyHash));
                if (row is not null && Db.Int(row[1]) == 1 && Db.Int(row[0]) >= limit) return false;
                if (row is null) db.Execute("INSERT dbo.GioiHanDangNhap(MaGioiHan,SoLan) VALUES (@p0,1)", Db.HashParameter(keyHash));
                else db.Execute("UPDATE dbo.GioiHanDangNhap SET SoLan=@p0,BatDau=CASE WHEN @p1=1 THEN BatDau ELSE SYSUTCDATETIME() END WHERE MaGioiHan=@p2", Db.Int(row[1]) == 1 ? Db.Int(row[0]) + 1 : 1, Db.Int(row[1]), Db.HashParameter(keyHash));
                db.Commit();
                return true;
            }
            catch (SqlException error) when (error.Number == 1205 && attempt < 5)
            {
                // A deadlock victim was rolled back. Retry only in a fresh transaction.
                Thread.Sleep(Math.Min(500, 25 * (1 << attempt)) + RandomNumberGenerator.GetInt32(10, 50));
            }
        }
    }
}
