namespace VanBan.Repositories;

internal sealed class SqlAuditRepository(Db db) : IAuditRepository
{
    public int Append(int actorId, string action, string target) => db.Execute("INSERT dbo.NhatKyQuanTri(MaTaiKhoan,HanhDong,DoiTuong) VALUES(@p0,@p1,@p2)", actorId, action, target);
    public List<object?[]> ListRecent() => db.Rows("SELECT TOP(80) n.MaNhatKy,n.HanhDong,n.DoiTuong,n.NgayTao,t.HoTen FROM dbo.NhatKyQuanTri n LEFT JOIN dbo.TaiKhoan t ON t.MaTaiKhoan=n.MaTaiKhoan ORDER BY n.MaNhatKy DESC");
}
