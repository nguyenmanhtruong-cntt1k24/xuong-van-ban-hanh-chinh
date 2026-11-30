using VanBan.Entities;

namespace VanBan.Repositories;

internal sealed class SqlCatalogRepository(Db db) : ICatalogRepository
{
    public List<string> ListTagNames() => db.Rows("SELECT TenThe FROM dbo.The ORDER BY TenThe").Select(row => (string)row[0]!).ToList();
    public int EnsureUnit(string name) => db.Execute("IF NOT EXISTS(SELECT 1 FROM dbo.DonVi WITH(UPDLOCK,HOLDLOCK) WHERE TenDonVi=@p0) INSERT dbo.DonVi(TenDonVi) VALUES(@p0)", name);
    public List<Tag> ListTags() => db.Entities<Tag>("SELECT * FROM dbo.The ORDER BY TenThe");
    public List<OrganizationalUnit> ListActiveUnits() => db.Entities<OrganizationalUnit>("SELECT * FROM dbo.DonVi WHERE DaXoa=0 ORDER BY MaDonVi");
    public List<Tag> LockTags() => db.Entities<Tag>("SELECT * FROM dbo.The WITH(UPDLOCK,HOLDLOCK) ORDER BY MaThe");
    public List<OrganizationalUnit> LockUnits() => db.Entities<OrganizationalUnit>("SELECT * FROM dbo.DonVi WITH(UPDLOCK,HOLDLOCK) ORDER BY MaDonVi");
    public string? FindTagName(string name) => db.Row("SELECT TenThe FROM dbo.The WHERE TenThe=@p0", name)?[0] as string;
    public int? FindDuplicateUnit(string name, int exceptId) => ScalarId("SELECT MaDonVi FROM dbo.DonVi WHERE TenDonVi=@p0 AND MaDonVi<>@p1", name, exceptId);
    public int InsertUnit(string name) => Db.Int(db.Row("INSERT dbo.DonVi(TenDonVi) OUTPUT INSERTED.MaDonVi VALUES(@p0)", name)![0]);
    public int RenameUnit(string name, int id) => db.Execute("UPDATE dbo.DonVi SET TenDonVi=@p0 WHERE MaDonVi=@p1", name, id);
    public int SoftDeleteUnit(int id) => db.Execute("UPDATE dbo.DonVi SET DaXoa=1 WHERE MaDonVi=@p0", id);
    public int? FindDuplicateTag(string? name, int exceptId) => ScalarId("SELECT MaThe FROM dbo.The WHERE TenThe=@p0 AND MaThe<>@p1", name, exceptId);
    public int InsertTag(string? name) => db.Execute("INSERT dbo.The(TenThe) VALUES(@p0)", name);
    public int RenameTag(string? name, int id) => db.Execute("UPDATE dbo.The SET TenThe=@p0 WHERE MaThe=@p1", name, id);
    public int DeleteTag(int id) => db.Execute("DELETE FROM dbo.The WHERE MaThe=@p0", id);
    public List<string> ListActiveUnitNames() => db.Rows("SELECT TenDonVi FROM dbo.DonVi WHERE DaXoa=0 ORDER BY MaDonVi").Select(row => (string)row[0]!).ToList();
    private int? ScalarId(string sql, params object?[] values) => db.Row(sql, values) is { } row ? Db.Int(row[0]) : null;
}
