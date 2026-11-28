namespace VanBan.Repositories;

internal sealed class SqlAccountsRepository(Db db) : IAccountsRepository
{
    public List<object?[]> ListActive() => db.Rows("SELECT MaTaiKhoan,TenDangNhap,HoTen,VaiTro,DangHoatDong,MaTruyCapBam FROM dbo.TaiKhoan WHERE DaXoa=0 ORDER BY MaTaiKhoan");
    public object?[]? LockId(int accountId) => db.Row("SELECT MaTaiKhoan FROM dbo.TaiKhoan WITH(UPDLOCK,HOLDLOCK) WHERE MaTaiKhoan=@p0 AND DaXoa=0", accountId);
    public int SoftDelete(int accountId) => db.Execute("UPDATE dbo.TaiKhoan SET DaXoa=1,DangHoatDong=0 WHERE MaTaiKhoan=@p0", accountId);
    public int UpdateRole(string role, bool active, int accountId) => db.Execute("UPDATE dbo.TaiKhoan SET VaiTro=@p0,DangHoatDong=@p1 WHERE MaTaiKhoan=@p2", role, active, accountId);
    public object?[]? FindDuplicateUsername(string username, int exceptId) => db.Row("SELECT MaTaiKhoan FROM dbo.TaiKhoan WITH(UPDLOCK,HOLDLOCK) WHERE TenDangNhap=@p0 AND MaTaiKhoan<>@p1", username, exceptId);
    public int Update(string username, string name, string role, bool active, int accountId) => db.Execute("UPDATE dbo.TaiKhoan SET TenDangNhap=@p0,HoTen=@p1,VaiTro=@p2,DangHoatDong=@p3 WHERE MaTaiKhoan=@p4", username, name, role, active, accountId);
    public object?[]? FindSessionAccount(string tokenHash) => db.Row("SELECT t.MaTaiKhoan,t.TenDangNhap,t.HoTen,t.VaiTro,t.DangHoatDong,t.MaTruyCapBam FROM dbo.TaiKhoan t JOIN dbo.PhienDangNhap p ON p.MaTaiKhoan=t.MaTaiKhoan WHERE p.MaPhienBam=@p0 AND p.DaThuHoi=0 AND p.NgayHetHan>SYSUTCDATETIME() AND t.DangHoatDong=1 AND t.DaXoa=0", tokenHash);
    public object?[]? LockRole(int accountId) => db.Row("SELECT VaiTro,DangHoatDong FROM dbo.TaiKhoan WITH (UPDLOCK,HOLDLOCK) WHERE MaTaiKhoan=@p0 AND DaXoa=0", accountId);
    public object?[]? LockUsername(string username) => db.Row("SELECT MaTaiKhoan FROM dbo.TaiKhoan WITH (UPDLOCK,HOLDLOCK) WHERE TenDangNhap=@p0", username);
    public int InsertProfile(string profile) => db.Execute("INSERT dbo.HoSoTrinhDuyet(MaTruyCapBam) VALUES (@p0)", profile);
    public object?[]? InsertAccount(string username, string name, string passwordHash, string role, string profile, bool active) => db.Row("INSERT dbo.TaiKhoan(TenDangNhap,HoTen,MatKhauBam,VaiTro,MaTruyCapBam,DangHoatDong) OUTPUT INSERTED.MaTaiKhoan VALUES (@p0,@p1,@p2,@p3,@p4,@p5)", username, name, passwordHash, role, profile, active);
    public object?[]? FindLogin(string username) => db.Row("SELECT MaTaiKhoan,TenDangNhap,HoTen,VaiTro,DangHoatDong,MaTruyCapBam,MatKhauBam FROM dbo.TaiKhoan WHERE TenDangNhap=@p0 AND DaXoa=0", username);
    public int InsertSession(string tokenHash, object? accountId) => db.Execute("INSERT dbo.PhienDangNhap(MaPhienBam,MaTaiKhoan,NgayHetHan) VALUES (@p0,@p1,DATEADD(day,7,SYSUTCDATETIME()))", tokenHash, accountId);
    public int ResetLoginAttempts(string hash) => db.Execute("UPDATE dbo.GioiHanDangNhap SET SoLan=0 WHERE MaGioiHan=@p0", Db.HashParameter(hash));
    public int RevokeSession(string tokenHash) => db.Execute("UPDATE dbo.PhienDangNhap SET DaThuHoi=1 WHERE MaPhienBam=@p0", tokenHash);
    public object?[]? LockPassword(int accountId) => db.Row("SELECT MatKhauBam FROM dbo.TaiKhoan WITH (UPDLOCK,HOLDLOCK) WHERE MaTaiKhoan=@p0", accountId);
    public int UpdatePassword(string passwordHash, int accountId) => db.Execute("UPDATE dbo.TaiKhoan SET MatKhauBam=@p0 WHERE MaTaiKhoan=@p1", passwordHash, accountId);
    public int RevokeAccountSessions(int accountId) => db.Execute("UPDATE dbo.PhienDangNhap SET DaThuHoi=1 WHERE MaTaiKhoan=@p0", accountId);
}
