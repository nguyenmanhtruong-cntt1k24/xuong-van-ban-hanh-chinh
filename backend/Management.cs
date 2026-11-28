using System.Text.Json.Nodes;

namespace VanBan;

public static class Management
{
    static readonly Dictionary<string, int> Fields = new() { ["title"] = 500, ["summary"] = 5000, ["body"] = 100000 };
    public static void Audit(Db db, Account user, string action, object target) => db.Execute("INSERT dbo.NhatKyQuanTri(MaTaiKhoan,HanhDong,DoiTuong) VALUES(@p0,@p1,@p2)", user.Id, action, target.ToString()![..Math.Min(250, target.ToString()!.Length)]);
    public static void Record(Db db, Account user, string id, string action)
    {
        db.Execute("INSERT dbo.PhienBanMau(MaMau,SoPhienBan,DuLieuJson,DangSuDung,DaXoa,MaTaiKhoan,HanhDong) SELECT MaMau,SoPhienBan,DuLieuJson,DangSuDung,DaXoa,@p0,@p1 FROM dbo.MauVanBan WHERE MaMau=@p2", user.Id, action, id); Audit(db, user, action, id);
    }
    public static object Snapshot(Db db, Account user)
    {
        var role = Auth.Check(db, user); var templates = new List<JsonObject>(); var trash = new List<JsonObject>();
        foreach (var r in db.Rows("SELECT DuLieuJson,DangSuDung,DaXoa,SoPhienBan,NgayCapNhat FROM dbo.MauVanBan ORDER BY ThuTu,MaMau"))
        { var item = Db.Object(r[0]); item["active"] = Db.Bool(r[1]); item["version"] = Db.Int(r[3]); item["updatedAt"] = Db.Iso(r[4]); (Db.Bool(r[2]) ? trash : templates).Add(item); }
        var tags = db.Rows("SELECT MaThe,TenThe FROM dbo.The ORDER BY TenThe").Select(r => new { id = Db.Int(r[0]), name = (string)r[1]!, count = templates.Count(t => t["tags"] is JsonArray a && a.Any(x => x?.GetValue<string>() == (string)r[1]!)) }).ToArray();
        var units = db.Rows("SELECT MaDonVi,TenDonVi FROM dbo.DonVi WHERE DaXoa=0 ORDER BY MaDonVi").Select(r => new { id = Db.Int(r[0]), name = (string)r[1]!, count = templates.Count(t => t["units"] is JsonArray a && a.Any(x => x?.GetValue<string>() == (string)r[1]!)) }).ToArray();
        var users = role == "quantri" ? db.Rows("SELECT MaTaiKhoan,TenDangNhap,HoTen,VaiTro,DangHoatDong,MaTruyCapBam FROM dbo.TaiKhoan WHERE DaXoa=0 ORDER BY MaTaiKhoan").Select(r => Auth.From(r).Public()).ToArray() : [];
        var activities = role == "quantri" ? db.Rows("SELECT TOP(80) n.MaNhatKy,n.HanhDong,n.DoiTuong,n.NgayTao,t.HoTen FROM dbo.NhatKyQuanTri n LEFT JOIN dbo.TaiKhoan t ON t.MaTaiKhoan=n.MaTaiKhoan ORDER BY n.MaNhatKy DESC").Select(r => new { id = Db.Int(r[0]), action = r[1], target = r[2], at = Db.Iso(r[3]), actor = r[4] ?? "Hệ thống" }).ToArray() : [];
        return new { users, templates, trash = role == "quantri" ? trash : [], tags, units = units.Select(x => x.name), unitRecords = units, activities, role };
    }
    public static List<object?[]> LockTags(Db db) => db.Rows("SELECT MaThe,TenThe FROM dbo.The WITH(UPDLOCK,HOLDLOCK) ORDER BY MaThe");
    public static List<object?[]> LockUnits(Db db) => db.Rows("SELECT MaDonVi,TenDonVi,DaXoa FROM dbo.DonVi WITH(UPDLOCK,HOLDLOCK) ORDER BY MaDonVi");
    public static List<string> SplitTags(IEnumerable<string> names) => names.SelectMany(n => n.Split(',')).Select(n => n.Trim()).Where(n => n.Length > 0).Select(n => char.ToUpperInvariant(n[0]) + n[1..]).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    public static List<string> EnsureTags(Db db, IEnumerable<string> names)
    {
        LockTags(db); var result = new List<string>();
        foreach (var name in SplitTags(names))
        {
            J.Require(name.Length <= 40, "Tên thẻ tối đa 40 ký tự.");
            var row = db.Row("SELECT TenThe FROM dbo.The WHERE TenThe=@p0", name);
            if (row is null) db.Execute("INSERT dbo.The(TenThe) VALUES(@p0)", name);
            result.Add(row is null ? name : (string)row[0]!);
        }
        return result.Distinct().ToList();
    }
    static object?[] Template(Db db, string id) => db.Row("SELECT DuLieuJson,DangSuDung,DaXoa,SoPhienBan FROM dbo.MauVanBan WITH(UPDLOCK,HOLDLOCK) WHERE MaMau=@p0", id) ?? throw new ApiError(400, "Không tìm thấy mẫu.");
    static void Content(Db db, JsonObject data)
    {
        foreach (var (key, max) in Fields) J.Text(data, key, max);
        data.Boolean("active");
        if (data.ContainsKey("fieldRules")) Storage.ValidateRules(data.String("body"), data["fieldRules"]);
        if (data.ContainsKey("tags")) { var tags = data.Strings("tags"); J.Require(tags.Count <= 12 && tags.All(t => t.Trim().Length is >= 1 and <= 40) && SplitTags(tags).Count <= 12, "Tối đa 12 thẻ, mỗi thẻ từ 1 đến 40 ký tự."); }
        if (data.ContainsKey("units")) Storage.ValidateUnits(db, data);
        if (data.ContainsKey("levels")) { var levels = data.Strings("levels"); J.Require(levels.Count > 0 && levels.All(Storage.Levels.Contains), "Chọn ít nhất một vai trò sử dụng mẫu hợp lệ."); }
        if (data.ContainsKey("cat")) J.Text(data, "cat", 250);
        if (data.ContainsKey("preview")) J.Require(data["preview"] is JsonArray preview && preview.Count <= 10000 && preview.All(x => x is JsonObject), "Bố cục mẫu phải là danh sách khối nội dung hợp lệ.");
    }
    public static void Write(Db db, Account user, string id, JsonObject item, bool active, bool deleted, string action)
    {
        db.Execute("UPDATE dbo.MauVanBan SET TieuDe=@p0,NhomCongViec=@p1,DuLieuJson=@p2,DangSuDung=@p3,DaXoa=@p4,SoPhienBan=SoPhienBan+1,NgayCapNhat=SYSUTCDATETIME() WHERE MaMau=@p5", item.String("title"), item.String("cat", "Chưa phân loại"), item.ToJsonString(), active, deleted, id); Record(db, user, id, action);
    }
    public static JsonObject Update(Db db, Account user, JsonObject data)
    {
        var kind = data.String("kind");
        if (kind is "create-user" or "edit-user" or "delete-user" or "user") return ManageUser(db, user, data);
        if (kind is "create-tag" or "rename-tag" or "delete-tag" or "merge-tag") return ManageTag(db, user, data);
        if (kind is "create-unit" or "rename-unit" or "delete-unit") return ManageUnit(db, user, data);
        Auth.Check(db, user, kind is "delete-template" or "restore-template" or "export-content" or "import-content");
        if (kind == "export-content") return new JsonObject { ["bundle"] = Bundle.Export(db) };
        if (kind == "import-content") return Bundle.Import(db, data["bundle"] as JsonObject ?? throw new ApiError(400, "Gói nội dung không hợp lệ."));
        var id = Storage.Id(data.String("id"));
        if (kind == "history")
        {
            Template(db, id);
            return new JsonObject { ["versions"] = new JsonArray(db.Rows("SELECT TOP(30) v.SoPhienBan,v.DuLieuJson,v.DangSuDung,v.DaXoa,v.NgayTao,t.HoTen,v.HanhDong FROM dbo.PhienBanMau v LEFT JOIN dbo.TaiKhoan t ON t.MaTaiKhoan=v.MaTaiKhoan WHERE v.MaMau=@p0 ORDER BY v.SoPhienBan DESC", id).Select(r => (JsonNode)new JsonObject { ["version"] = Db.Int(r[0]), ["item"] = Db.Object(r[1]), ["active"] = Db.Bool(r[2]), ["deleted"] = Db.Bool(r[3]), ["at"] = Db.Iso(r[4]), ["actor"] = (string?)r[5] ?? "Hệ thống", ["action"] = (string)r[6]! }).ToArray()) };
        }
        LockTags(db); LockUnits(db);
        if (kind is "create-template" or "duplicate-template")
        {
            JsonObject item; bool active;
            if (kind == "duplicate-template")
            {
                var source = Template(db, Storage.Id(data.String("sourceId"))); J.Require(!Db.Bool(source[2]), "Không thể nhân bản mẫu trong thùng rác.");
                item = Db.Object(source[0]); item["units"] = J.Array((item["units"] is JsonArray ? item.Strings("units") : []).Where(Storage.Units(db).Contains));
                var title = item.String("title"); item["title"] = title[..Math.Min(490, title.Length)] + " (bản sao)"; active = false;
            }
            else
            {
                Content(db, data); item = new JsonObject(); foreach (var key in Fields.Keys) item[key] = key == "body" ? data.String(key) : data.String(key).Trim();
                item["cat"] = data.ContainsKey("cat") ? data.String("cat").Trim() : "Chưa phân loại"; item["fieldRules"] = data["fieldRules"]?.DeepClone() ?? new JsonArray(); item["levels"] = data["levels"]?.DeepClone() ?? J.Array(Storage.Levels); item["tools"] = "Claude · ChatGPT · Gemini"; item["preview"] = data["preview"]?.DeepClone() ?? new JsonArray(); item["tags"] = J.Array(EnsureTags(db, data.ContainsKey("tags") ? data.Strings("tags") : [])); item["units"] = J.Array(Storage.ValidateUnits(db, data)); active = data.Boolean("active");
            }
            item["id"] = id;
            J.Require(db.Row("SELECT MaMau FROM dbo.MauVanBan WITH(UPDLOCK,HOLDLOCK) WHERE MaMau=@p0", id) is null, "Mã mẫu đã tồn tại, kể cả trong thùng rác. Hãy chọn mã khác.");
            db.Execute("INSERT dbo.MauVanBan(MaMau,NhomCongViec,TieuDe,DuLieuJson,ThuTu,DangSuDung) VALUES(@p0,@p1,@p2,@p3,(SELECT ISNULL(MAX(ThuTu),0)+1 FROM dbo.MauVanBan),@p4)", id, item.String("cat"), item.String("title"), item.ToJsonString(), active); Record(db, user, id, kind); return new JsonObject { ["id"] = id };
        }
        var row = Template(db, id); var current = Db.Object(row[0]); var isActive = Db.Bool(row[1]); var deleted = Db.Bool(row[2]); var version = Db.Int(row[3]);
        if (data.ContainsKey("expectedVersion")) J.Require(data.Integer("expectedVersion") == version, "Mẫu đã được người khác cập nhật. Hãy tải lại dữ liệu trước khi lưu.");
        if (kind == "restore-template") { J.Require(deleted, "Mẫu không nằm trong thùng rác."); Write(db, user, id, current, false, false, kind); return new JsonObject(); }
        J.Require(!deleted, "Mẫu đã nằm trong thùng rác. Hãy khôi phục trước.");
        if (kind == "delete-template") Write(db, user, id, current, false, true, kind);
        else if (kind == "restore-version")
        {
            var saved = db.Row("SELECT DuLieuJson FROM dbo.PhienBanMau WHERE MaMau=@p0 AND SoPhienBan=@p1", id, data.Integer("version")); J.Require(saved is not null, "Không tìm thấy phiên bản.");
            current = Db.Object(saved![0]); current["tags"] = J.Array(EnsureTags(db, current.ContainsKey("tags") ? current.Strings("tags") : [])); current["units"] = J.Array((current.ContainsKey("units") ? current.Strings("units") : []).Where(Storage.Units(db).Contains)); Write(db, user, id, current, false, false, kind);
        }
        else if (kind == "template")
        {
            Content(db, data);
            if (data.ContainsKey("fieldRules")) current["fieldRules"] = data["fieldRules"]?.DeepClone(); else if (data.String("body") != current.String("body")) current["fieldRules"] = new JsonArray();
            foreach (var key in Fields.Keys) current[key] = key == "body" ? data.String(key) : data.String(key).Trim();
            if (data.ContainsKey("tags")) current["tags"] = J.Array(EnsureTags(db, data.Strings("tags")));
            if (data.ContainsKey("levels")) current["levels"] = J.Array(data.Strings("levels").Distinct());
            if (data.ContainsKey("units")) current["units"] = J.Array(Storage.ValidateUnits(db, data));
            if (data.ContainsKey("cat")) current["cat"] = data.String("cat").Trim();
            if (data.ContainsKey("preview")) current["preview"] = data["preview"]?.DeepClone();
            Write(db, user, id, current, data.Boolean("active"), false, kind);
        }
        else throw new ApiError(400, "Thao tác quản lý không hợp lệ.");
        return new JsonObject();
    }
    static JsonObject ManageUser(Db db, Account user, JsonObject data)
    {
        Auth.Check(db, user, true); var kind = data.String("kind"); var target = kind == "create-user" ? 0 : data.Integer("id");
        if (kind != "create-user") { J.Require(target != user.Id, "Hãy dùng mục tài khoản cá nhân để sửa tài khoản đang đăng nhập."); J.Require(db.Row("SELECT MaTaiKhoan FROM dbo.TaiKhoan WITH(UPDLOCK,HOLDLOCK) WHERE MaTaiKhoan=@p0 AND DaXoa=0", target) is not null, "Không tìm thấy tài khoản."); }
        if (kind == "delete-user") db.Execute("UPDATE dbo.TaiKhoan SET DaXoa=1,DangHoatDong=0 WHERE MaTaiKhoan=@p0", target);
        else
        {
            var role = data.String("role"); var active = data.Boolean("active"); J.Require(role is "quantri" or "bientap" or "nguoidung", "Vai trò không hợp lệ.");
            if (kind == "user") db.Execute("UPDATE dbo.TaiKhoan SET VaiTro=@p0,DangHoatDong=@p1 WHERE MaTaiKhoan=@p2", role, active, target);
            else if (kind == "create-user") target = Auth.Register(db, data, role, active).Id;
            else
            {
                var name = J.Text(data, "name", 120); var login = Auth.Username(data.String("username"));
                J.Require(db.Row("SELECT MaTaiKhoan FROM dbo.TaiKhoan WITH(UPDLOCK,HOLDLOCK) WHERE TenDangNhap=@p0 AND MaTaiKhoan<>@p1", login, target) is null, "Tên đăng nhập đã được sử dụng, kể cả tài khoản đã xóa.");
                db.Execute("UPDATE dbo.TaiKhoan SET TenDangNhap=@p0,HoTen=@p1,VaiTro=@p2,DangHoatDong=@p3 WHERE MaTaiKhoan=@p4", login, name, role, active, target);
                if (data.String("password").Length > 0) db.Execute("UPDATE dbo.TaiKhoan SET MatKhauBam=@p0 WHERE MaTaiKhoan=@p1", Auth.PasswordHash(data.String("password")), target);
            }
        }
        db.Execute("UPDATE dbo.PhienDangNhap SET DaThuHoi=1 WHERE MaTaiKhoan=@p0", target); Audit(db, user, kind, target); return new JsonObject { ["id"] = target };
    }
    static JsonObject ManageUnit(Db db, Account user, JsonObject data)
    {
        var kind = data.String("kind"); Auth.Check(db, user, kind == "delete-unit"); LockTags(db); var rows = LockUnits(db); var name = kind == "delete-unit" ? "" : J.Text(data, "name", 200); var id = kind == "create-unit" ? 0 : data.Integer("id");
        if (kind != "delete-unit") J.Require(db.Row("SELECT MaDonVi FROM dbo.DonVi WHERE TenDonVi=@p0 AND MaDonVi<>@p1", name, id) is null, "Tên đơn vị đã tồn tại hoặc đã được gỡ. Hãy chọn tên khác.");
        if (kind == "create-unit") { var created = Db.Int(db.Row("INSERT dbo.DonVi(TenDonVi) OUTPUT INSERTED.MaDonVi VALUES(@p0)", name)![0]); Audit(db, user, kind, name); return new JsonObject { ["id"] = created }; }
        var old = rows.FirstOrDefault(r => Db.Int(r[0]) == id && !Db.Bool(r[2])); J.Require(old is not null, "Không tìm thấy đơn vị. Vui lòng tải lại danh sách.");
        Propagate(db, user, "units", (string)old![1]!, kind == "rename-unit" ? name : null, kind);
        if (kind == "rename-unit") db.Execute("UPDATE dbo.DonVi SET TenDonVi=@p0 WHERE MaDonVi=@p1", name, id); else db.Execute("UPDATE dbo.DonVi SET DaXoa=1 WHERE MaDonVi=@p0", id);
        Audit(db, user, kind, old[1] + (name.Length > 0 ? " → " + name : "")); return new JsonObject();
    }
    static JsonObject ManageTag(Db db, Account user, JsonObject data)
    {
        var kind = data.String("kind"); Auth.Check(db, user, kind != "create-tag"); var rows = LockTags(db); LockUnits(db); var id = kind == "create-tag" ? 0 : data.Integer("id"); string? name = null;
        if (kind is "create-tag" or "rename-tag") { name = J.Text(data, "name", 40); J.Require(!name.Contains(','), "Mỗi lần nhập một thẻ riêng, không dùng dấu phẩy."); J.Require(db.Row("SELECT MaThe FROM dbo.The WHERE TenThe=@p0 AND MaThe<>@p1", name, id) is null, "Tên thẻ đã tồn tại."); }
        if (kind == "create-tag") { db.Execute("INSERT dbo.The(TenThe) VALUES(@p0)", name); Audit(db, user, kind, name!); return new JsonObject(); }
        var old = rows.FirstOrDefault(r => Db.Int(r[0]) == id); J.Require(old is not null, "Không tìm thấy thẻ. Vui lòng tải lại danh sách.");
        if (kind == "merge-tag") { var target = data.Integer("targetId"); J.Require(target != id, "Chọn một thẻ đích khác thẻ nguồn."); name = (string?)rows.FirstOrDefault(r => Db.Int(r[0]) == target)?[1]; J.Require(name is not null, "Không tìm thấy thẻ đích."); }
        Propagate(db, user, "tags", (string)old![1]!, name, kind);
        if (kind == "rename-tag") db.Execute("UPDATE dbo.The SET TenThe=@p0 WHERE MaThe=@p1", name, id); else db.Execute("DELETE FROM dbo.The WHERE MaThe=@p0", id);
        Audit(db, user, kind, old[1] + (name is not null ? " → " + name : "")); return new JsonObject();
    }
    static void Propagate(Db db, Account user, string field, string old, string? name, string action)
    {
        foreach (var r in db.Rows("SELECT MaMau,DuLieuJson,DangSuDung,DaXoa FROM dbo.MauVanBan WITH(UPDLOCK,HOLDLOCK)"))
        {
            var item = Db.Object(r[1]); if (!item.ContainsKey(field) || !item.Strings(field).Contains(old)) continue;
            item[field] = J.Array(item.Strings(field).Select(t => t == old ? name : t).Where(t => t is not null).Select(t => t!).Distinct()); Write(db, user, (string)r[0]!, item, Db.Bool(r[2]), Db.Bool(r[3]), action);
        }
    }
}
