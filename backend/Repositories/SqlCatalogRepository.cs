namespace VanBan.Repositories;

internal sealed class SqlCatalogRepository(Db db) : ICatalogRepository
{
    public List<object?[]> ListTagNames() => db.Rows("SELECT TenThe FROM dbo.The ORDER BY TenThe");
    public int EnsureUnit(string name) => db.Execute("IF NOT EXISTS(SELECT 1 FROM dbo.DonVi WITH(UPDLOCK,HOLDLOCK) WHERE TenDonVi=@p0) INSERT dbo.DonVi(TenDonVi) VALUES(@p0)", name);
    public List<object?[]> ListTags() => db.Rows("SELECT MaThe,TenThe FROM dbo.The ORDER BY TenThe");
    public List<object?[]> ListActiveUnits() => db.Rows("SELECT MaDonVi,TenDonVi FROM dbo.DonVi WHERE DaXoa=0 ORDER BY MaDonVi");
    public List<object?[]> LockTags() => db.Rows("SELECT MaThe,TenThe FROM dbo.The WITH(UPDLOCK,HOLDLOCK) ORDER BY MaThe");
    public List<object?[]> LockUnits() => db.Rows("SELECT MaDonVi,TenDonVi,DaXoa FROM dbo.DonVi WITH(UPDLOCK,HOLDLOCK) ORDER BY MaDonVi");
    public object?[]? FindTagName(string name) => db.Row("SELECT TenThe FROM dbo.The WHERE TenThe=@p0", name);
    public object?[]? FindDuplicateUnit(string name, int exceptId) => db.Row("SELECT MaDonVi FROM dbo.DonVi WHERE TenDonVi=@p0 AND MaDonVi<>@p1", name, exceptId);
    public object?[]? InsertUnit(string name) => db.Row("INSERT dbo.DonVi(TenDonVi) OUTPUT INSERTED.MaDonVi VALUES(@p0)", name);
    public int RenameUnit(string name, int id) => db.Execute("UPDATE dbo.DonVi SET TenDonVi=@p0 WHERE MaDonVi=@p1", name, id);
    public int SoftDeleteUnit(int id) => db.Execute("UPDATE dbo.DonVi SET DaXoa=1 WHERE MaDonVi=@p0", id);
    public object?[]? FindDuplicateTag(string? name, int exceptId) => db.Row("SELECT MaThe FROM dbo.The WHERE TenThe=@p0 AND MaThe<>@p1", name, exceptId);
    public int InsertTag(string? name) => db.Execute("INSERT dbo.The(TenThe) VALUES(@p0)", name);
    public int RenameTag(string? name, int id) => db.Execute("UPDATE dbo.The SET TenThe=@p0 WHERE MaThe=@p1", name, id);
    public int DeleteTag(int id) => db.Execute("DELETE FROM dbo.The WHERE MaThe=@p0", id);
    public List<object?[]> ListActiveUnitNames() => db.Rows("SELECT TenDonVi FROM dbo.DonVi WHERE DaXoa=0 ORDER BY MaDonVi");
}
