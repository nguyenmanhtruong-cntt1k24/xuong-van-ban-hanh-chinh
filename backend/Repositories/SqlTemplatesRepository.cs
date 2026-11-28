namespace VanBan.Repositories;

internal sealed class SqlTemplatesRepository(Db db) : ITemplatesRepository
{
    public List<object?[]> ListForExport() => db.Rows("SELECT DuLieuJson,ThuTu,DangSuDung,DaXoa FROM dbo.MauVanBan ORDER BY ThuTu,MaMau");
    public int InsertImported(string id, string category, string title, string json, int order, bool active, bool deleted) => db.Execute("INSERT dbo.MauVanBan(MaMau,NhomCongViec,TieuDe,DuLieuJson,ThuTu,DangSuDung,DaXoa) VALUES(@p0,@p1,@p2,@p3,@p4,@p5,@p6)", id, category, title, json, order, active, deleted);
    public int RecordBaseline(string id) => db.Execute("INSERT dbo.PhienBanMau(MaMau,SoPhienBan,DuLieuJson,DangSuDung,DaXoa,HanhDong) SELECT MaMau,SoPhienBan,DuLieuJson,DangSuDung,DaXoa,'baseline' FROM dbo.MauVanBan WHERE MaMau=@p0", id);
    public int RecordVersion(int actorId, string action, string id) => db.Execute("INSERT dbo.PhienBanMau(MaMau,SoPhienBan,DuLieuJson,DangSuDung,DaXoa,MaTaiKhoan,HanhDong) SELECT MaMau,SoPhienBan,DuLieuJson,DangSuDung,DaXoa,@p0,@p1 FROM dbo.MauVanBan WHERE MaMau=@p2", actorId, action, id);
    public List<object?[]> ListManaged() => db.Rows("SELECT DuLieuJson,DangSuDung,DaXoa,SoPhienBan,NgayCapNhat FROM dbo.MauVanBan ORDER BY ThuTu,MaMau");
    public object?[]? LockTemplate(string id) => db.Row("SELECT DuLieuJson,DangSuDung,DaXoa,SoPhienBan FROM dbo.MauVanBan WITH(UPDLOCK,HOLDLOCK) WHERE MaMau=@p0", id);
    public int Update(string title, string category, string json, bool active, bool deleted, string id) => db.Execute("UPDATE dbo.MauVanBan SET TieuDe=@p0,NhomCongViec=@p1,DuLieuJson=@p2,DangSuDung=@p3,DaXoa=@p4,SoPhienBan=SoPhienBan+1,NgayCapNhat=SYSUTCDATETIME() WHERE MaMau=@p5", title, category, json, active, deleted, id);
    public List<object?[]> ListHistory(string id) => db.Rows("SELECT TOP(30) v.SoPhienBan,v.DuLieuJson,v.DangSuDung,v.DaXoa,v.NgayTao,t.HoTen,v.HanhDong FROM dbo.PhienBanMau v LEFT JOIN dbo.TaiKhoan t ON t.MaTaiKhoan=v.MaTaiKhoan WHERE v.MaMau=@p0 ORDER BY v.SoPhienBan DESC", id);
    public object?[]? LockId(string id) => db.Row("SELECT MaMau FROM dbo.MauVanBan WITH(UPDLOCK,HOLDLOCK) WHERE MaMau=@p0", id);
    public int Insert(string id, string category, string title, string json, bool active) => db.Execute("INSERT dbo.MauVanBan(MaMau,NhomCongViec,TieuDe,DuLieuJson,ThuTu,DangSuDung) VALUES(@p0,@p1,@p2,@p3,(SELECT ISNULL(MAX(ThuTu),0)+1 FROM dbo.MauVanBan),@p4)", id, category, title, json, active);
    public object?[]? FindVersion(string id, int version) => db.Row("SELECT DuLieuJson FROM dbo.PhienBanMau WHERE MaMau=@p0 AND SoPhienBan=@p1", id, version);
    public List<object?[]> LockAll() => db.Rows("SELECT MaMau,DuLieuJson,DangSuDung,DaXoa FROM dbo.MauVanBan WITH(UPDLOCK,HOLDLOCK)");
    public List<object?[]> ListPublished() => db.Rows("SELECT DuLieuJson FROM dbo.MauVanBan WHERE DangSuDung=1 AND DaXoa=0 ORDER BY ThuTu,MaMau");
    public object?[]? FindPublishedId(string id) => db.Row("SELECT MaMau FROM dbo.MauVanBan WHERE MaMau=@p0 AND DangSuDung=1 AND DaXoa=0", id);
    public List<object?[]> ListIds() => db.Rows("SELECT MaMau FROM dbo.MauVanBan");
}
