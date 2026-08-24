using SQLite;

namespace FurnitureCuttingAssistant.Data.Migrations;

public sealed class Migration003ProjectArchive : IDatabaseMigration
{
    public int Version => 3;

    public void Apply(SQLiteConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        connection.Execute("ALTER TABLE projects ADD COLUMN is_archived INTEGER NOT NULL DEFAULT 0 CHECK (is_archived IN (0,1))");
        connection.Execute("CREATE INDEX ix_projects_archive_updated ON projects(is_archived, updated_at DESC)");
    }
}
