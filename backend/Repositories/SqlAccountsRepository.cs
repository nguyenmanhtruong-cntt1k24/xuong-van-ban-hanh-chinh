using VanBan.Entities;

namespace VanBan.Repositories;

internal sealed class SqlAccountsRepository(Db db) : IAccountsRepository
{
    public List<UserAccount> ListActive() => db.Entities<UserAccount>("SELECT * FROM dbo.TaiKhoan WHERE DaXoa=0 ORDER BY MaTaiKhoan");
    public int? LockId(int accountId) => ScalarId("SELECT MaTaiKhoan FROM dbo.TaiKhoan WITH(UPDLOCK,HOLDLOCK) WHERE MaTaiKhoan=@p0 AND DaXoa=0", accountId);
    public int SoftDelete(int accountId) => db.Execute("UPDATE dbo.TaiKhoan SET DaXoa=1,DangHoatDong=0 WHERE MaTaiKhoan=@p0", accountId);
    public int UpdateRole(string role, bool active, int accountId) => db.Execute("UPDATE dbo.TaiKhoan SET VaiTro=@p0,DangHoatDong=@p1 WHERE MaTaiKhoan=@p2", role, active, accountId);
    public int? FindDuplicateUsername(string username, int exceptId) => ScalarId("SELECT MaTaiKhoan FROM dbo.TaiKhoan WITH(UPDLOCK,HOLDLOCK) WHERE TenDangNhap=@p0 AND MaTaiKhoan<>@p1", username, exceptId);
    public int Update(string username, string name, string role, bool active, int accountId) => db.Execute("UPDATE dbo.TaiKhoan SET TenDangNhap=@p0,HoTen=@p1,VaiTro=@p2,DangHoatDong=@p3 WHERE MaTaiKhoan=@p4", username, name, role, active, accountId);
    public UserAccount? FindSessionAccount(string tokenHash) => db.Entities<UserAccount>("SELECT t.* FROM dbo.TaiKhoan t JOIN dbo.PhienDangNhap p ON p.MaTaiKhoan=t.MaTaiKhoan WHERE p.MaPhienBam=@p0 AND p.DaThuHoi=0 AND p.NgayHetHan>SYSUTCDATETIME() AND t.DangHoatDong=1 AND t.DaXoa=0", Db.HashParameter(tokenHash)).FirstOrDefault();
    public UserAccount? LockRole(int accountId) => db.Entities<UserAccount>("SELECT * FROM dbo.TaiKhoan WITH (UPDLOCK,HOLDLOCK) WHERE MaTaiKhoan=@p0 AND DaXoa=0", accountId).FirstOrDefault();
    public int? LockUsername(string username) => ScalarId("SELECT MaTaiKhoan FROM dbo.TaiKhoan WITH (UPDLOCK,HOLDLOCK) WHERE TenDangNhap=@p0", username);
    public int InsertProfile(string profile) => db.Execute("INSERT dbo.HoSoTrinhDuyet(MaTruyCapBam) VALUES (@p0)", profile);
    public int InsertAccount(string username, string name, string passwordHash, string role, string profile, bool active) => Db.Int(db.Row("INSERT dbo.TaiKhoan(TenDangNhap,HoTen,MatKhauBam,VaiTro,MaTruyCapBam,DangHoatDong) OUTPUT INSERTED.MaTaiKhoan VALUES (@p0,@p1,@p2,@p3,@p4,@p5)", username, name, passwordHash, role, profile, active)![0]);
    public UserAccount? FindLogin(string username) => db.Entities<UserAccount>("SELECT * FROM dbo.TaiKhoan WHERE TenDangNhap=@p0 AND DaXoa=0", username).FirstOrDefault();
    public int InsertSession(string tokenHash, int accountId) => db.Execute("INSERT dbo.PhienDangNhap(MaPhienBam,MaTaiKhoan,NgayHetHan) VALUES (@p0,@p1,DATEADD(day,7,SYSUTCDATETIME()))", tokenHash, accountId);
    public int ResetLoginAttempts(string hash) => db.Execute("UPDATE dbo.GioiHanDangNhap SET SoLan=0 WHERE MaGioiHan=@p0", Db.HashParameter(hash));
    public int RevokeSession(string tokenHash) => db.Execute("UPDATE dbo.PhienDangNhap SET DaThuHoi=1 WHERE MaPhienBam=@p0", tokenHash);
    public UserAccount? LockPassword(int accountId) => db.Entities<UserAccount>("SELECT * FROM dbo.TaiKhoan WITH (UPDLOCK,HOLDLOCK) WHERE MaTaiKhoan=@p0", accountId).FirstOrDefault();
    public int UpdatePassword(string passwordHash, int accountId) => db.Execute("UPDATE dbo.TaiKhoan SET MatKhauBam=@p0 WHERE MaTaiKhoan=@p1", passwordHash, accountId);
    public int RevokeAccountSessions(int accountId) => db.Execute("UPDATE dbo.PhienDangNhap SET DaThuHoi=1 WHERE MaTaiKhoan=@p0", accountId);
    private int? ScalarId(string sql, params object?[] values) => db.Row(sql, values) is { } row ? Db.Int(row[0]) : null;
}
