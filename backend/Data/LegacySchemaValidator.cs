using System.Text;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace VanBan.Data;

/// <summary>Validates structural equivalence before adopting a database created by schema.sql.</summary>
internal static class LegacySchemaValidator
{
    private static string Normalize(string? value)
    {
        var result = new StringBuilder();
        var quoted = false;
        var sql = value ?? "";
        for (var index = 0; index < sql.Length; index++)
        {
            var character = sql[index];
            if (character == '\'')
            {
                result.Append(character);
                if (quoted && index + 1 < sql.Length && sql[index + 1] == '\'')
                    result.Append(sql[++index]); // Escaped SQL quote: preserve both characters.
                else quoted = !quoted;
            }
            else if (quoted) result.Append(character); // Never normalize the contents of a SQL literal.
            else if (!char.IsWhiteSpace(character) && character is not ('[' or ']' or '(' or ')'))
                result.Append(char.ToLowerInvariant(character));
        }
        return result.ToString();
    }
    private static void Require(bool valid, string detail)
    {
        if (!valid) throw new ApiError(400, "Schema hiện hữu không khớp migration ban đầu: " + detail + ". Không ghi lịch sử migration; hãy đối chiếu schema trên bản sao dữ liệu.");
    }

    public static void Validate(ApplicationDbContext context, SqlConnection connection, SqlTransaction transaction)
    {
        // Runtime models omit some relational annotations; use the same design model as migrations.
        var model = context.GetService<IDesignTimeModel>().Model;
        foreach (var entity in model.GetEntityTypes())
        {
            var table = entity.GetTableName()!;
            var store = StoreObjectIdentifier.Table(table, "dbo");
            var columns = Rows(connection, transaction, """
                SELECT c.name, t.name, c.max_length, c.scale, c.is_nullable, c.is_identity,
                       d.definition, c.collation_name, c.is_computed,
                       CONVERT(bigint, i.seed_value), CONVERT(bigint, i.increment_value)
                FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id
                LEFT JOIN sys.default_constraints d ON d.object_id=c.default_object_id
                LEFT JOIN sys.identity_columns i ON i.object_id=c.object_id AND i.column_id=c.column_id
                WHERE c.object_id=OBJECT_ID(@table) ORDER BY c.column_id
                """, table);
            var properties = entity.GetProperties().ToArray();
            Require(columns.Count == properties.Length, table + ": số cột");
            foreach (var property in properties)
            {
                var name = property.GetColumnName(store)!;
                var column = columns.SingleOrDefault(column => (string)column[0]! == name);
                Require(column is not null, table + "." + name + ": thiếu cột");
                var type = (string)column![1]!;
                var actualType = type switch
                {
                    "varchar" or "char" or "nvarchar" or "nchar" => type + "(" + (Convert.ToInt32(column[2]) == -1 ? "max" : (Convert.ToInt32(column[2]) / (type.StartsWith('n') ? 2 : 1)).ToString()) + ")",
                    "datetime2" => "datetime2",
                    _ => type
                };
                Require(actualType == property.GetColumnType(), table + "." + name + ": kiểu/độ dài");
                Require((bool)column[4]! == property.IsNullable && !(bool)column[8]!, table + "." + name + ": null/computed");
                if (type == "datetime2") Require(Convert.ToInt32(column[3]) == 7, table + "." + name + ": precision");
                var identity = property.GetValueGenerationStrategy() == SqlServerValueGenerationStrategy.IdentityColumn;
                Require((bool)column[5]! == identity, table + "." + name + ": identity");
                if (identity) Require(Convert.ToInt64(column[9]) == 1 && Convert.ToInt64(column[10]) == 1, table + "." + name + ": identity seed/increment");
                Require(Normalize(column[6] as string) == Normalize(property.GetDefaultValueSql()), table + "." + name + ": default");
                if (property.GetCollation() is { } collation)
                    Require(string.Equals(column[7] as string, collation, StringComparison.OrdinalIgnoreCase), table + "." + name + ": collation");
            }

            var primary = Rows(connection, transaction, """
                SELECT c.name FROM sys.indexes i
                JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id
                JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id
                WHERE i.object_id=OBJECT_ID(@table) AND i.is_primary_key=1 AND i.is_disabled=0 ORDER BY ic.key_ordinal
                """, table).Select(row => (string)row[0]!).ToArray();
            Require(primary.SequenceEqual(entity.FindPrimaryKey()!.Properties.Select(property => property.GetColumnName(store)!)), table + ": primary key");

            var unique = Rows(connection, transaction, """
                SELECT i.index_id, c.name, i.has_filter, i.is_disabled FROM sys.indexes i
                JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id
                JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id
                WHERE i.object_id=OBJECT_ID(@table) AND i.is_unique=1 AND i.is_primary_key=0 AND ic.key_ordinal>0
                ORDER BY i.index_id, ic.key_ordinal
                """, table);
            Require(unique.All(row => !(bool)row[2]! && !(bool)row[3]!), table + ": unique index bị lọc/vô hiệu hóa");
            var actualUnique = unique.GroupBy(row => (int)row[0]!).Select(group => string.Join(",", group.Select(row => row[1]))).ToHashSet();
            var expectedUnique = entity.GetIndexes().Where(index => index.IsUnique).Select(index => string.Join(",", index.Properties.Select(property => property.GetColumnName(store)))).ToHashSet();
            Require(actualUnique.SetEquals(expectedUnique), table + ": unique keys");

            var foreign = Rows(connection, transaction, """
                SELECT fk.object_id, c.name, OBJECT_SCHEMA_NAME(fk.referenced_object_id), OBJECT_NAME(fk.referenced_object_id), rc.name,
                       fk.delete_referential_action, fk.update_referential_action, fk.is_disabled, fk.is_not_trusted
                FROM sys.foreign_keys fk JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id=fk.object_id
                JOIN sys.columns c ON c.object_id=fk.parent_object_id AND c.column_id=fkc.parent_column_id
                JOIN sys.columns rc ON rc.object_id=fk.referenced_object_id AND rc.column_id=fkc.referenced_column_id
                WHERE fk.parent_object_id=OBJECT_ID(@table) ORDER BY fk.object_id, fkc.constraint_column_id
                """, table);
            Require(foreign.All(row => Convert.ToInt32(row[5]) == 0 && Convert.ToInt32(row[6]) == 0 && !(bool)row[7]! && !(bool)row[8]!), table + ": foreign key actions/trust");
            var actualForeign = foreign.GroupBy(row => (int)row[0]!).Select(group => string.Join(",", group.Select(row => row[1])) + "->" + group.First()[2] + "." + group.First()[3] + ":" + string.Join(",", group.Select(row => row[4]))).ToHashSet();
            var expectedForeign = entity.GetForeignKeys().Select(foreignKey =>
            {
                var principal = foreignKey.PrincipalEntityType;
                var principalStore = StoreObjectIdentifier.Table(principal.GetTableName()!, principal.GetSchema());
                return string.Join(",", foreignKey.Properties.Select(property => property.GetColumnName(store))) + "->dbo." + principal.GetTableName() + ":" + string.Join(",", foreignKey.PrincipalKey.Properties.Select(property => property.GetColumnName(principalStore)));
            }).ToHashSet();
            Require(actualForeign.SetEquals(expectedForeign), table + ": foreign keys");

            var checks = Rows(connection, transaction, "SELECT definition,is_disabled,is_not_trusted FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(@table)", table);
            Require(checks.Count == entity.GetCheckConstraints().Count() && checks.All(row => !(bool)row[1]! && !(bool)row[2]!), table + ": check constraints");
            foreach (var check in entity.GetCheckConstraints())
            {
                var expected = Normalize(check.Sql);
                Require(checks.Any(row => Normalize((string)row[0]!) == expected ||
                    (table == "TaiKhoan" && expected == "vaitroin'quantri','bientap','nguoidung'" && Normalize((string)row[0]!) == "vaitro='nguoidung'orvaitro='bientap'orvaitro='quantri'")), table + ": " + check.Name);
            }
        }
    }

    private static List<object?[]> Rows(SqlConnection connection, SqlTransaction transaction, string sql, string table)
    {
        using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("@table", "dbo." + table);
        using var reader = command.ExecuteReader();
        var result = new List<object?[]>();
        while (reader.Read())
        {
            var row = new object[reader.FieldCount]; reader.GetValues(row);
            result.Add(row.Select(value => value is DBNull ? null : value).ToArray());
        }
        return result;
    }
}
