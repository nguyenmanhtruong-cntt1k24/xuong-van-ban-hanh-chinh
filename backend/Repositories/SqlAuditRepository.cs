using VanBan.Entities;

namespace VanBan.Repositories;

internal sealed class SqlAuditRepository(Db db) : IAuditRepository
{
    public int Append(int actorId, string action, string target) => db.Execute("INSERT dbo.NhatKyQuanTri(MaTaiKhoan,HanhDong,DoiTuong) VALUES(@p0,@p1,@p2)", actorId, action, target);
    public List<AuditActivity> ListRecent()
    {
        var entries = db.Entities<AuditEntry>("SELECT TOP(80) * FROM dbo.NhatKyQuanTri ORDER BY MaNhatKy DESC");
        var actors = db.Entities<UserAccount>("SELECT t.* FROM dbo.TaiKhoan t WHERE EXISTS(SELECT 1 FROM (SELECT TOP(80) MaTaiKhoan FROM dbo.NhatKyQuanTri ORDER BY MaNhatKy DESC) recent WHERE recent.MaTaiKhoan=t.MaTaiKhoan)").ToDictionary(account => account.Id, account => account.FullName);
        return entries.Select(entry => new AuditActivity(entry, entry.AccountId is { } actorId ? actors.GetValueOrDefault(actorId) : null)).ToList();
    }
}
