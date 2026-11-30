using VanBan.Entities;

namespace VanBan.Repositories;

internal sealed class SqlTemplatesRepository(Db db) : ITemplatesRepository
{
    public List<DocumentTemplate> ListForExport() => db.Entities<DocumentTemplate>("SELECT * FROM dbo.MauVanBan ORDER BY ThuTu,MaMau");
    public int InsertImported(string id, string category, string title, string json, int order, bool active, bool deleted) => db.Execute("INSERT dbo.MauVanBan(MaMau,NhomCongViec,TieuDe,DuLieuJson,ThuTu,DangSuDung,DaXoa) VALUES(@p0,@p1,@p2,@p3,@p4,@p5,@p6)", id, category, title, json, order, active, deleted);
    public int RecordBaseline(string id) => db.Execute("INSERT dbo.PhienBanMau(MaMau,SoPhienBan,DuLieuJson,DangSuDung,DaXoa,HanhDong) SELECT MaMau,SoPhienBan,DuLieuJson,DangSuDung,DaXoa,'baseline' FROM dbo.MauVanBan WHERE MaMau=@p0", id);
    public int RecordVersion(int actorId, string action, string id) => db.Execute("INSERT dbo.PhienBanMau(MaMau,SoPhienBan,DuLieuJson,DangSuDung,DaXoa,MaTaiKhoan,HanhDong) SELECT MaMau,SoPhienBan,DuLieuJson,DangSuDung,DaXoa,@p0,@p1 FROM dbo.MauVanBan WHERE MaMau=@p2", actorId, action, id);
    public List<DocumentTemplate> ListManaged() => db.Entities<DocumentTemplate>("SELECT * FROM dbo.MauVanBan ORDER BY ThuTu,MaMau");
    public DocumentTemplate? LockTemplate(string id) => db.Entities<DocumentTemplate>("SELECT * FROM dbo.MauVanBan WITH(UPDLOCK,HOLDLOCK) WHERE MaMau=@p0", id).FirstOrDefault();
    public int Update(string title, string category, string json, bool active, bool deleted, string id) => db.Execute("UPDATE dbo.MauVanBan SET TieuDe=@p0,NhomCongViec=@p1,DuLieuJson=@p2,DangSuDung=@p3,DaXoa=@p4,SoPhienBan=SoPhienBan+1,NgayCapNhat=SYSUTCDATETIME() WHERE MaMau=@p5", title, category, json, active, deleted, id);
    public List<TemplateHistoryEntry> ListHistory(string id)
    {
        var versions = db.Entities<TemplateVersion>("SELECT TOP(30) * FROM dbo.PhienBanMau WHERE MaMau=@p0 ORDER BY SoPhienBan DESC", id);
        var names = db.Entities<UserAccount>("SELECT t.* FROM dbo.TaiKhoan t WHERE EXISTS(SELECT 1 FROM dbo.PhienBanMau v WHERE v.MaMau=@p0 AND v.MaTaiKhoan=t.MaTaiKhoan)", id).ToDictionary(account => account.Id, account => account.FullName);
        return versions.Select(version => new TemplateHistoryEntry(version, version.AccountId is { } actorId ? names.GetValueOrDefault(actorId) : null)).ToList();
    }
    public string? LockId(string id) => db.Row("SELECT MaMau FROM dbo.MauVanBan WITH(UPDLOCK,HOLDLOCK) WHERE MaMau=@p0", id)?[0] as string;
    public int Insert(string id, string category, string title, string json, bool active) => db.Execute("INSERT dbo.MauVanBan(MaMau,NhomCongViec,TieuDe,DuLieuJson,ThuTu,DangSuDung) VALUES(@p0,@p1,@p2,@p3,(SELECT ISNULL(MAX(ThuTu),0)+1 FROM dbo.MauVanBan),@p4)", id, category, title, json, active);
    public TemplateVersion? FindVersion(string id, int version) => db.Entities<TemplateVersion>("SELECT * FROM dbo.PhienBanMau WHERE MaMau=@p0 AND SoPhienBan=@p1", id, version).FirstOrDefault();
    public List<DocumentTemplate> LockAll() => db.Entities<DocumentTemplate>("SELECT * FROM dbo.MauVanBan WITH(UPDLOCK,HOLDLOCK)");
    public List<DocumentTemplate> ListPublished() => db.Entities<DocumentTemplate>("SELECT * FROM dbo.MauVanBan WHERE DangSuDung=1 AND DaXoa=0 ORDER BY ThuTu,MaMau");
    public string? FindPublishedId(string id) => db.Row("SELECT MaMau FROM dbo.MauVanBan WHERE MaMau=@p0 AND DangSuDung=1 AND DaXoa=0", id)?[0] as string;
    public List<string> ListIds() => db.Rows("SELECT MaMau FROM dbo.MauVanBan").Select(row => (string)row[0]!).ToList();
}
