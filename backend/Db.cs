using Microsoft.EntityFrameworkCore;
using VanBan.Data;
using Microsoft.Data.SqlClient;
using VanBan.Repositories;
using System.Data;
using System.Text.Json.Nodes;

namespace VanBan;

public sealed class ApiError(int status, string message) : Exception(message) { public int Status { get; } = status; }

// Each operation owns a transaction. Bound parameters are used for every user value.
public sealed class Db : IUnitOfWork
{
    public IAccountsRepository Accounts { get; }
    public ITemplatesRepository Templates { get; }
    public ICatalogRepository Catalog { get; }
    public IStateRepository State { get; }
    public IAuditRepository Audit { get; }
    public SqlConnection Connection { get; }
    public SqlTransaction Transaction { get; }
    internal ApplicationDbContext Context { get; }
    public Db(IConfiguration config)
    {
        var connection = SqlServerConfiguration.ConnectionString(config);
        Connection = new SqlConnection(connection);
        Connection.Open();
        Transaction = Connection.BeginTransaction(IsolationLevel.Serializable);
        Context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(Connection, options => options.CommandTimeout(20).MigrationsHistoryTable("__EFMigrationsHistory", "dbo")).Options);
        Context.Database.UseTransaction(Transaction);
        Accounts = new SqlAccountsRepository(this);
        Templates = new SqlTemplatesRepository(this);
        Catalog = new SqlCatalogRepository(this);
        State = new SqlStateRepository(this);
        Audit = new SqlAuditRepository(this);
    }
    public SqlCommand Command(string sql, params object?[] values)
    {
        var command = new SqlCommand(sql, Connection, Transaction) { CommandTimeout = 20 };
        for (int i = 0; i < values.Length; i++)
        {
            var value = values[i];
            if (value is SqlParameter typed) { typed.ParameterName = "@p" + i; command.Parameters.Add(typed); continue; }
            var parameter = command.Parameters.AddWithValue("@p" + i, value ?? DBNull.Value);
            // JSON and Unicode remain nvarchar(max), not truncated to guessed lengths.
            if (value is string text) { parameter.SqlDbType = SqlDbType.NVarChar; parameter.Size = text.Length > 4000 ? -1 : Math.Max(1, text.Length); }
            if (value is DateTime) { parameter.SqlDbType = SqlDbType.DateTime2; parameter.Scale = 7; }
        }
        return command;
    }
    public List<object?[]> Rows(string sql, params object?[] values)
    {
        using var command = Command(sql, values);
        using var reader = command.ExecuteReader();
        var rows = new List<object?[]>();
        while (reader.Read()) { var row = new object[reader.FieldCount]; reader.GetValues(row); rows.Add(row.Select(x => x is DBNull ? null : x).ToArray()); }
        return rows;
    }
    public object?[]? Row(string sql, params object?[] values) => Rows(sql, values).FirstOrDefault();
    public int Execute(string sql, params object?[] values) { using var command = Command(sql, values); return command.ExecuteNonQuery(); }
    internal List<T> Entities<T>(string sql, params object?[] values) where T : class
    {
        using var command = Command(sql, values);
        var parameters = command.Parameters.Cast<SqlParameter>().ToArray();
        command.Parameters.Clear();
        return Context.Set<T>().FromSqlRaw(sql, parameters.Cast<object>().ToArray()).AsNoTracking().ToList();
    }
    public void CheckSchema()
    {
        foreach (var table in new[] { "TaiKhoan", "PhienDangNhap", "GioiHanDangNhap", "MauVanBan", "BanNhap", "ThietLapNguoiDung", "HoSoTrinhDuyet", "The", "DonVi", "PhienBanMau", "NhatKyQuanTri", "NangCapUngDung" })
            Rows($"SELECT TOP(0) * FROM dbo.{table}");
    }
    public void Commit() => Transaction.Commit();
    public void Dispose() { Context.Dispose(); Transaction.Dispose(); Connection.Dispose(); }
    public static JsonObject Object(object? value) => JsonNode.Parse((string)value!)!.AsObject();
    public static int Int(object? value) => Convert.ToInt32(value);
    public static bool Bool(object? value) => Convert.ToBoolean(value);
    public static string Iso(object? value) => DateTime.SpecifyKind((DateTime)value!, DateTimeKind.Utc).ToString("O");
    public static SqlParameter HashParameter(string hash) => new() { SqlDbType = SqlDbType.Char, Size = 64, Value = hash };
}

public static class J
{
    public static string String(this JsonObject data, string key, string fallback = "") => data[key] is JsonValue v && v.TryGetValue<string>(out var s) ? s : fallback;
    public static int Integer(this JsonObject data, string key) => data[key] is JsonValue v && v.TryGetValue<int>(out var i) ? i : throw new ApiError(400, $"Trường {key} phải là số nguyên.");
    public static bool Boolean(this JsonObject data, string key) => data[key] is JsonValue v && v.TryGetValue<bool>(out var b) ? b : throw new ApiError(400, $"Trạng thái {key} không hợp lệ.");
    public static List<string> Strings(this JsonObject data, string key) => data[key] is JsonArray a && a.All(x => x is JsonValue v && v.TryGetValue<string>(out _)) ? a.Select(x => x!.GetValue<string>()).ToList() : throw new ApiError(400, $"Danh sách {key} không hợp lệ.");
    public static JsonArray Array(IEnumerable<string> values) => new(values.Select(x => (JsonNode?)JsonValue.Create(x)).ToArray());
    public static void Require(bool condition, string error) { if (!condition) throw new ApiError(400, error); }
    public static string Text(JsonObject data, string key, int max)
    {
        var text = data.String(key); Require(text.Trim().Length > 0 && text.Length <= max, $"Trường {key} cần từ 1 đến {max} ký tự."); return text.Trim();
    }
}
