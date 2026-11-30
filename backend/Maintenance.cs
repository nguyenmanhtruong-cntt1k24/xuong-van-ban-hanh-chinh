using System.Globalization;
using System.IO.Compression;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using VanBan.Data;

namespace VanBan;

public static partial class Maintenance
{
    static readonly string[] TableOrder = ["HoSoTrinhDuyet", "MauVanBan", "TaiKhoan", "The", "DonVi", "ThietLapNguoiDung", "BanNhap", "GioiHanDangNhap", "PhienDangNhap", "PhienBanMau", "NhatKyQuanTri", "NangCapUngDung"];
    [GeneratedRegex("^[A-Za-z][A-Za-z0-9_]{0,100}$", RegexOptions.CultureInvariant)] private static partial Regex DatabaseName();
    static string Schema() => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "database", "schema.sql"));
    public static Task<bool> Run(string[] args, IConfiguration configuration)
    {
        var command = args.FirstOrDefault();
        if (command is not ("--initialize" or "--migrate" or "--create-admin" or "--import-content" or "--restore-private" or "--export-content" or "--verify-private")) return Task.FromResult(false);
        try
        {
            if (command is "--initialize" or "--migrate")
            {
                J.Require(args.Length == 1, "Dùng --initialize hoặc --migrate, không thêm đối số.");
                SchemaMigrator.Apply(configuration);
                Console.WriteLine("Thao tác hoàn tất.");
            }
            else if (command == "--restore-private")
            {
                J.Require(args.Length == 3, "Dùng --restore-private đường-dẫn.zip TênDatabaseMới");
                Restore(configuration, args[1], args[2]);
            }
            else
            {
                using var db = new Db(configuration);
                if (command == "--verify-private") { J.Require(args.Length == 2, "Dùng --verify-private đường-dẫn.zip"); Verify(db, args[1]); }
                if (command == "--create-admin")
                {
                    Console.Write("Tên đăng nhập quản trị: "); var username = Console.ReadLine() ?? ""; Console.Write("Họ tên: "); var name = Console.ReadLine() ?? "";
                    Console.Write("Mật khẩu (ít nhất 10 ký tự): "); var password = ReadSecret(); Console.Write("Nhập lại mật khẩu: "); var confirmation = ReadSecret(); J.Require(password == confirmation, "Hai mật khẩu không khớp.");
                    Auth.Register(db, new JsonObject { ["username"] = username, ["name"] = name, ["password"] = password }, "quantri");
                }
                if (command == "--import-content") { J.Require(args.Length == 2, "Dùng --import-content đường-dẫn.json"); var bundle = JsonNode.Parse(File.ReadAllText(args[1])) as JsonObject ?? throw new ApiError(400, "Gói nội dung không hợp lệ."); Console.WriteLine(Bundle.Import(db, bundle).ToJsonString()); }
                if (command == "--export-content")
                {
                    J.Require(args.Length == 2, "Dùng --export-content đường-dẫn-mới.json"); var bundle = Bundle.Export(db); using var file = new FileStream(args[1], FileMode.CreateNew); System.Text.Json.JsonSerializer.Serialize(file, bundle);
                }
                db.Commit(); Console.WriteLine("Thao tác hoàn tất.");
            }
        }
        catch (ApiError error) { Console.Error.WriteLine(error.Message); Environment.ExitCode = 1; }
        catch (Exception) { Console.Error.WriteLine("Không thực hiện được. Kiểm tra cấu hình SQL Server, quyền truy cập và định dạng dữ liệu. Không có dữ liệu hiện hữu nào bị ghi đè."); Environment.ExitCode = 1; }
        return Task.FromResult(true);
    }
    static string ReadSecret()
    {
        if (Console.IsInputRedirected) return Console.ReadLine() ?? "";
        var chars = new List<char>();
        while (true) { var key = Console.ReadKey(true); if (key.Key == ConsoleKey.Enter) { Console.WriteLine(); return new string(chars.ToArray()); } if (key.Key == ConsoleKey.Backspace) { if (chars.Count > 0) chars.RemoveAt(chars.Count - 1); } else if (!char.IsControl(key.KeyChar)) chars.Add(key.KeyChar); }
    }
    static object? Decode(JsonNode? value)
    {
        if (value is null) return null;
        if (value is JsonObject typed)
        {
            J.Require(typed.Count == 1, "Giá trị sao lưu không hợp lệ.");
            if (typed.ContainsKey("$datetime")) return DateTime.Parse(typed.String("$datetime"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            if (typed.ContainsKey("$decimal")) return decimal.Parse(typed.String("$decimal"), CultureInfo.InvariantCulture);
            if (typed.ContainsKey("$bytes")) return Convert.FromHexString(typed.String("$bytes"));
            throw new ApiError(400, "Kiểu giá trị sao lưu không được hỗ trợ.");
        }
        var v = value.AsValue(); if (v.TryGetValue<string>(out var text)) return text; if (v.TryGetValue<bool>(out var b)) return b; if (v.TryGetValue<int>(out var i)) return i; if (v.TryGetValue<long>(out var l)) return l; if (v.TryGetValue<decimal>(out var d)) return d; throw new ApiError(400, "Giá trị sao lưu không hợp lệ.");
    }
    static void Verify(Db db, string archivePath)
    {
        using var archive = ZipFile.OpenRead(archivePath); var entry = archive.GetEntry("database-private.json") ?? throw new ApiError(400, "Không tìm thấy sao lưu.");
        J.Require(entry.Length <= 256L * 1024 * 1024, "Sao lưu quá lớn."); using var reader = new StreamReader(entry.Open());
        var snapshot = JsonNode.Parse(reader.ReadToEnd())!.AsObject(); J.Require(snapshot.String("format") == "sqlserver-logical-private-v1", "Sai định dạng sao lưu."); var tables = snapshot["tables"]!.AsObject();
        J.Require(tables.Count == TableOrder.Length && TableOrder.All(tables.ContainsKey), "Cần đầy đủ 12 bảng.");
        foreach (var name in TableOrder)
        {
            var data = tables[name]!.AsObject(); var columns = data.Strings("columns"); var actual = db.Rows("SELECT name FROM sys.columns WHERE object_id=OBJECT_ID(@p0) ORDER BY column_id", "dbo." + name).Select(r => (string)r[0]!).ToHashSet();
            J.Require(columns.Count == actual.Count && columns.Distinct().Count() == columns.Count && columns.All(actual.Contains), "Cột sao lưu không khớp: " + name);
            var backupRows = data["rows"]!.AsArray(); var rows = db.Rows($"SELECT {string.Join(',', columns.Select(c => "[" + c + "]"))} FROM dbo.[{name}]"); J.Require(backupRows.Count == rows.Count, "Số dòng không khớp: " + name);
            var actualRows = rows.Select(r => Canonical(r)).Order(StringComparer.Ordinal).ToArray();
            var expectedRows = backupRows.Select(r => { var values = r!.AsArray().Select(Decode).ToArray(); if (name == "PhienDangNhap") values[columns.IndexOf("DaThuHoi")] = true; return Canonical(values); }).Order(StringComparer.Ordinal).ToArray();
            J.Require(actualRows.SequenceEqual(expectedRows), "Dữ liệu từng ô không khớp: " + name);
        }
        Console.WriteLine("PASS: 12 bảng, tất cả dòng/cột trùng bản sao; toàn bộ phiên đã thu hồi.");
    }
    static string Canonical(object?[] values) => System.Text.Json.JsonSerializer.Serialize(values.Select(v => v switch { DateTime d => d.ToString("yyyy-MM-ddTHH:mm:ss.fffffff", CultureInfo.InvariantCulture), bool b => b ? "1" : "0", byte[] bytes => Convert.ToHexStringLower(bytes), IFormattable f => f.ToString(null, CultureInfo.InvariantCulture), _ => v?.ToString() }).ToArray());
    static void Restore(IConfiguration configuration, string archivePath, string target)
    {
        J.Require(DatabaseName().IsMatch(target) && !new[] { "master", "model", "tempdb", "msdb" }.Contains(target.ToLowerInvariant()), "Tên database mới không hợp lệ.");
        using var archive = ZipFile.OpenRead(archivePath); var entry = archive.GetEntry("database-private.json") ?? throw new ApiError(400, "Không tìm thấy dữ liệu sao lưu.");
        J.Require(entry.Length <= 256L * 1024 * 1024, "Sao lưu quá lớn.");
        using var reader = new StreamReader(entry.Open()); var snapshot = JsonNode.Parse(reader.ReadToEnd())?.AsObject() ?? throw new ApiError(400, "Sao lưu không hợp lệ.");
        J.Require(snapshot.String("format") == "sqlserver-logical-private-v1" && snapshot["tables"] is JsonObject, "Không hỗ trợ định dạng sao lưu.");
        var tables = snapshot["tables"]!.AsObject(); J.Require(tables.Count == TableOrder.Length && TableOrder.All(tables.ContainsKey), "Sao lưu cần đầy đủ 12 bảng hiện tại.");
        var original = SqlServerConfiguration.ConnectionString(configuration);
        var cs = new SqlConnectionStringBuilder(original); J.Require(!string.Equals(cs.InitialCatalog, target, StringComparison.OrdinalIgnoreCase), "Từ chối khôi phục vào database đang cấu hình. Hãy chọn database mới."); cs.InitialCatalog = "master";
        using (var master = new SqlConnection(cs.ConnectionString))
        {
            master.Open(); using var exists = new SqlCommand("SELECT DB_ID(@target)", master); exists.Parameters.AddWithValue("@target", target);
            J.Require(exists.ExecuteScalar() is DBNull, "Database đích đã tồn tại; không thay đổi dữ liệu.");
            using var create = new SqlCommand($"CREATE DATABASE [{target}]", master); create.ExecuteNonQuery();
        }
        cs.InitialCatalog = target; var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = cs.ConnectionString }).Build();
        using var db = new Db(config); db.Execute(Schema()); var counts = new JsonObject();
        foreach (var name in TableOrder)
        {
            var data = tables[name]!.AsObject(); var columns = data.Strings("columns");
            var actual = db.Rows("SELECT name FROM sys.columns WHERE object_id=OBJECT_ID(@p0) ORDER BY column_id", "dbo." + name).Select(r => (string)r[0]!).ToHashSet();
            J.Require(columns.Count == actual.Count && columns.Distinct().Count() == columns.Count && columns.All(actual.Contains), "Cột sao lưu không khớp cấu trúc: " + name);
            J.Require(data["rows"] is JsonArray, "Dữ liệu bảng không hợp lệ."); var rows = data["rows"]!.AsArray();
            var identity = db.Row("SELECT name FROM sys.identity_columns WHERE object_id=OBJECT_ID(@p0)", "dbo." + name) is not null;
            if (identity) db.Execute($"SET IDENTITY_INSERT dbo.[{name}] ON");
            var sql = $"INSERT dbo.[{name}]({string.Join(',', columns.Select(c => "[" + c + "]"))}) VALUES({string.Join(',', columns.Select((_, i) => "@p" + i))})";
            foreach (var r in rows)
            {
                J.Require(r is JsonArray row && row.Count == columns.Count, "Số cột dữ liệu sao lưu không hợp lệ."); var values = r!.AsArray().Select(Decode).ToArray(); if (name == "PhienDangNhap") values[columns.IndexOf("DaThuHoi")] = true; db.Execute(sql, values);
            }
            if (identity) db.Execute($"SET IDENTITY_INSERT dbo.[{name}] OFF");
            var count = Db.Int(db.Row($"SELECT COUNT(*) FROM dbo.[{name}]")![0]); J.Require(count == rows.Count, "Số dòng khôi phục không khớp."); counts[name] = count;
        }
        db.Commit();
        SchemaMigrator.Apply(config);
        Console.WriteLine(new JsonObject { ["database"] = target, ["counts"] = counts, ["sessions"] = "revoked; sign in again" }.ToJsonString());
    }
}
