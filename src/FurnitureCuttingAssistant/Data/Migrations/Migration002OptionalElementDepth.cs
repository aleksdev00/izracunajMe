using SQLite;
using System.Text.RegularExpressions;

namespace FurnitureCuttingAssistant.Data.Migrations;

/// <summary>Makes depth nullable for databases created by legacy builds that required it.</summary>
public sealed class Migration002OptionalElementDepth : IDatabaseMigration
{
    public int Version => 2;

    public void Apply(SQLiteConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        var depth = connection.Query<ColumnInfo>("PRAGMA table_info(furniture_elements)")
            .SingleOrDefault(column => string.Equals(column.Name, "depth_mm", StringComparison.OrdinalIgnoreCase));
        if (depth is null || depth.NotNull == 0) return;

        var table = connection.Query<SchemaRow>("SELECT sql FROM sqlite_schema WHERE type='table' AND name='furniture_elements'").Single();
        var nullableSql = Regex.Replace(table.Sql, @"\bdepth_mm\s+([A-Z]+)\s+NOT\s+NULL\b", "depth_mm $1 NULL", RegexOptions.IgnoreCase);
        if (nullableSql == table.Sql) throw new InvalidOperationException("Legacy depth constraint could not be migrated safely.");

        // SQLite documents writable_schema as the generalized migration path for constraint-only schema changes.
        // No rows are copied or replaced, so all identifiers and dependent foreign keys remain intact.
        connection.Execute("PRAGMA writable_schema=ON");
        try
        {
            connection.Execute("UPDATE sqlite_schema SET sql=? WHERE type='table' AND name='furniture_elements'", nullableSql);
            var schemaVersion = connection.ExecuteScalar<int>("PRAGMA schema_version");
            connection.Execute($"PRAGMA schema_version = {schemaVersion + 1}");
        }
        finally { connection.Execute("PRAGMA writable_schema=OFF"); }
    }

    private sealed class ColumnInfo
    {
        [Column("name")] public string Name { get; set; } = string.Empty;
        [Column("notnull")] public int NotNull { get; set; }
    }

    private sealed class SchemaRow
    {
        [Column("sql")] public string Sql { get; set; } = string.Empty;
    }
}
