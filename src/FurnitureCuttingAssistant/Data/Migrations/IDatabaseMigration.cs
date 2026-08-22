using SQLite;

namespace FurnitureCuttingAssistant.Data.Migrations;

public interface IDatabaseMigration
{
    int Version { get; }
    void Apply(SQLiteConnection connection);
}
