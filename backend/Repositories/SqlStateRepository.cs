using VanBan.Entities;

namespace VanBan.Repositories;

internal sealed class SqlStateRepository(Db db) : IStateRepository
{
    public List<UserSetting> ListSettings(string profile) => db.Entities<UserSetting>("SELECT * FROM dbo.ThietLapNguoiDung WHERE MaTruyCapBam=@p0", profile);
    public List<DocumentDraft> ListDrafts(string profile) => db.Entities<DocumentDraft>("SELECT * FROM dbo.BanNhap WHERE MaTruyCapBam=@p0", profile);
    public int EnsureProfile(string profile) => db.Execute("IF NOT EXISTS(SELECT 1 FROM dbo.HoSoTrinhDuyet WITH(UPDLOCK,HOLDLOCK) WHERE MaTruyCapBam=@p0) INSERT dbo.HoSoTrinhDuyet(MaTruyCapBam) VALUES(@p0)", profile);
    public void Save(string profile, string key, string json, bool draft)
    {
        EnsureProfile(profile);
        // Both identifiers come solely from this boolean, never request data.
        var table = draft ? "BanNhap" : "ThietLapNguoiDung";
        var column = draft ? "MaMau" : "KhoaThietLap";
        if (db.Execute($"UPDATE dbo.{table} WITH(UPDLOCK,SERIALIZABLE) SET DuLieuJson=@p0,NgayCapNhat=SYSUTCDATETIME() WHERE MaTruyCapBam=@p1 AND {column}=@p2", json, profile, key) == 0)
            db.Execute($"INSERT dbo.{table}(MaTruyCapBam,{column},DuLieuJson) VALUES(@p0,@p1,@p2)", profile, key, json);
    }
}
