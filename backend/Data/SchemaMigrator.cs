using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace VanBan.Data;

public static class SchemaMigrator
{
    public static void Apply(IConfiguration configuration)
    {
        var connectionString = SqlServerConfiguration.ConnectionString(configuration);
        var database = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
        J.Require(!new[] { "master", "model", "msdb", "tempdb" }.Contains(database, StringComparer.OrdinalIgnoreCase), "Từ chối chạy migration trên database hệ thống. Chọn database nghiệp vụ hoặc QA riêng.");
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "dbo")).Options;
        using var context = new ApplicationDbContext(options);
        // The database must exist. This avoids accidentally creating a database from a mistyped name.
        context.Database.OpenConnection();
        var connection = (SqlConnection)context.Database.GetDbConnection();
        var migrations = context.Database.GetMigrations().ToArray();
        var initial = migrations.First();
        var applied = context.Database.GetAppliedMigrations().ToArray();
        J.Require(applied.All(migrations.Contains), "Database có migration không thuộc bản source này; không thay đổi schema.");
        if (applied.Length == 0)
        {
            using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
            context.Database.UseTransaction(transaction);
            using (var schemaLock = new SqlCommand("DECLARE @result int; EXEC @result=sys.sp_getapplock @Resource=N'VanBan.SchemaMigration',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=20000; IF @result<0 THROW 51000,'Cannot acquire schema migration lock',1;", connection, transaction))
                schemaLock.ExecuteNonQuery();
            var names = context.Model.GetEntityTypes().Select(entity => entity.GetTableName()!).ToArray();
            using var count = new SqlCommand("SELECT COUNT(*) FROM sys.tables WHERE schema_id=SCHEMA_ID('dbo') AND name IN (" + string.Join(",", names.Select((_, index) => "@p" + index)) + ")", connection, transaction);
            for (int index = 0; index < names.Length; index++) count.Parameters.AddWithValue("@p" + index, names[index]);
            var existing = Convert.ToInt32(count.ExecuteScalar());
            J.Require(existing == 0 || existing == names.Length, "Schema chỉ có một phần các bảng cần thiết; không tự bổ sung hoặc ghi lịch sử migration. Hãy đối chiếu trên bản sao database.");
            // Another CLI process may have adopted the schema while this process waited for the lock.
            if (existing == names.Length && !context.Database.GetAppliedMigrations().Contains(initial))
            {
                LegacySchemaValidator.Validate(context, connection, transaction);
                var history = context.GetService<IHistoryRepository>();
                using var baseline = new SqlCommand(history.GetCreateIfNotExistsScript() + history.GetInsertScript(new HistoryRow(initial, ProductInfo.GetVersion())), connection, transaction);
                baseline.ExecuteNonQuery();
                Console.WriteLine("Đã đối chiếu đủ schema legacy và ghi baseline migration; dữ liệu nghiệp vụ giữ nguyên.");
            }
            transaction.Commit();
            context.Database.UseTransaction(null);
        }
        // Only the explicit CLI calls this method; web startup never applies migrations.
        context.Database.Migrate();
        Console.WriteLine("Migration SQL Server đã cập nhật; không còn migration đang chờ.");
    }
}
