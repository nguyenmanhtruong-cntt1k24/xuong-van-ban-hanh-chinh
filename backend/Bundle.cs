using System.Text.Json.Nodes;

namespace VanBan;

public static class Bundle
{
    static readonly HashSet<string> Keys = ["id", "cat", "title", "summary", "body", "levels", "tools", "preview", "tags", "units", "fieldRules"];
    public static void Validate(JsonObject bundle)
    {
        J.Require(bundle.All(x => new[] { "format", "templates", "tags", "units" }.Contains(x.Key)) && bundle.Integer("format") == 1 && bundle["templates"] is JsonArray && bundle["tags"] is JsonArray, "Snapshot phải là gói nội dung phiên bản 1, không chứa tài khoản/bản nháp.");
        var tags = bundle.Strings("tags"); J.Require(tags.All(t => t.Trim().Length is >= 1 and <= 40 && !t.Contains(',')), "Tên thẻ không hợp lệ.");
        var units = bundle.ContainsKey("units") ? bundle.Strings("units") : []; ValidateNames(units);
        var ids = new HashSet<string>();
        foreach (var row in (JsonArray)bundle["templates"]!)
        {
            J.Require(row is JsonObject r && r.Count == 4 && new[] { "item", "order", "active", "deleted" }.All(r.ContainsKey) && r["item"] is JsonObject, "Snapshot chỉ chứa nội dung mẫu, thứ tự và trạng thái.");
            var record = (JsonObject)row!; var item = (JsonObject)record["item"]!;
            J.Require(item.All(x => Keys.Contains(x.Key)) && ids.Add(Storage.Id(item.String("id"))), "Mã mẫu trùng hoặc mẫu chứa trường ngoài nội dung được phép.");
            J.Text(item, "title", 500); J.Text(item, "cat", 250); J.Text(item, "summary", 5000); J.Text(item, "body", 100000);
            record.Integer("order"); record.Boolean("active"); record.Boolean("deleted");
            var levels = item.Strings("levels"); J.Require(levels.Count > 0 && levels.All(Storage.Levels.Contains) && item["preview"] is JsonArray, "Bố cục hoặc vai trò sử dụng mẫu không hợp lệ.");
            var assignedTags = item.ContainsKey("tags") ? item.Strings("tags") : []; J.Require(assignedTags.Count <= 12 && assignedTags.All(tags.Contains), "Mẫu tham chiếu thẻ không có trong snapshot hoặc vượt 12 thẻ.");
            var assignedUnits = item.ContainsKey("units") ? item.Strings("units") : []; ValidateNames(assignedUnits);
            J.Require(!bundle.ContainsKey("units") || assignedUnits.All(units.Contains), "Đơn vị của mẫu không có trong danh mục snapshot.");
            if (item.ContainsKey("fieldRules")) Storage.ValidateRules(item.String("body"), item["fieldRules"]);
        }
    }
    static void ValidateNames(List<string> names) => J.Require(names.Distinct().Count() == names.Count && names.All(n => n.Length is >= 1 and <= 200 && n == n.Trim()), "Danh mục đơn vị không hợp lệ.");
    public static JsonObject Export(Db db)
    {
        var templates = new JsonArray();
        foreach (var row in db.Rows("SELECT DuLieuJson,ThuTu,DangSuDung,DaXoa FROM dbo.MauVanBan ORDER BY ThuTu,MaMau"))
        {
            var source = Db.Object(row[0]); var item = new JsonObject(); foreach (var (key, value) in source) if (Keys.Contains(key)) item[key] = value?.DeepClone();
            templates.Add(new JsonObject { ["item"] = item, ["order"] = Db.Int(row[1]), ["active"] = Db.Bool(row[2]), ["deleted"] = Db.Bool(row[3]) });
        }
        var bundle = new JsonObject { ["format"] = 1, ["templates"] = templates, ["tags"] = J.Array(db.Rows("SELECT TenThe FROM dbo.The ORDER BY TenThe").Select(r => (string)r[0]!)), ["units"] = J.Array(Storage.Units(db)) }; Validate(bundle); return bundle;
    }
    public static JsonObject Import(Db db, JsonObject bundle)
    {
        Validate(bundle); Management.EnsureTags(db, bundle.Strings("tags")); var records = Management.LockUnits(db);
        var units = (bundle.ContainsKey("units") ? bundle.Strings("units") : []).Concat(((JsonArray)bundle["templates"]!).SelectMany(r => r!["item"] is JsonObject item && item.ContainsKey("units") ? item.Strings("units") : [])).Distinct();
        foreach (var name in units)
        {
            var existing = records.FirstOrDefault(r => string.Equals((string)r[1]!, name, StringComparison.OrdinalIgnoreCase));
            J.Require(existing is null || !Db.Bool(existing[2]), "Snapshot tham chiếu đơn vị đã gỡ; không tự khôi phục đơn vị.");
            if (existing is null) db.Execute("IF NOT EXISTS(SELECT 1 FROM dbo.DonVi WITH(UPDLOCK,HOLDLOCK) WHERE TenDonVi=@p0) INSERT dbo.DonVi(TenDonVi) VALUES(@p0)", name);
        }
        var inserted = 0; var skipped = 0;
        foreach (var r in (JsonArray)bundle["templates"]!)
        {
            var row = (JsonObject)r!; var item = (JsonObject)row["item"]!.DeepClone(); var id = item.String("id");
            if (db.Row("SELECT MaMau FROM dbo.MauVanBan WITH(UPDLOCK,HOLDLOCK) WHERE MaMau=@p0", id) is not null) { skipped++; continue; }
            item["tags"] = J.Array(Management.EnsureTags(db, item.ContainsKey("tags") ? item.Strings("tags") : [])); item["units"] = J.Array(Storage.ValidateUnits(db, item));
            db.Execute("INSERT dbo.MauVanBan(MaMau,NhomCongViec,TieuDe,DuLieuJson,ThuTu,DangSuDung,DaXoa) VALUES(@p0,@p1,@p2,@p3,@p4,@p5,@p6)", id, item.String("cat"), item.String("title"), item.ToJsonString(), row.Integer("order"), row.Boolean("active"), row.Boolean("deleted"));
            db.Execute("INSERT dbo.PhienBanMau(MaMau,SoPhienBan,DuLieuJson,DangSuDung,DaXoa,HanhDong) SELECT MaMau,SoPhienBan,DuLieuJson,DangSuDung,DaXoa,'baseline' FROM dbo.MauVanBan WHERE MaMau=@p0", id); inserted++;
        }
        return new JsonObject { ["inserted"] = inserted, ["skipped"] = skipped };
    }
}
