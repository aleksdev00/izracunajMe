using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Migrations;
using Microsoft.Extensions.Logging.Abstractions;
using SQLite;

namespace FurnitureCuttingAssistant.Tests;

public sealed class DatabaseInfrastructureTests
{
    [Fact]
    public async Task FreshInitializationCreatesSchemaAndIsIdempotent()
    {
        await using var database = await TestDatabase.CreateAsync();
        var connection = await database.Service.GetConnectionAsync();
        var tables = await connection.QueryScalarsAsync<string>("SELECT name FROM sqlite_master WHERE type = 'table'");
        var expected = new[] { "schema_migrations", "projects", "furniture_elements", "materials", "project_materials", "parts", "edge_bands", "edge_band_assignments", "app_settings" };

        Assert.All(expected, table => Assert.Contains(table, tables));
        Assert.Equal(1, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM schema_migrations WHERE version = 1"));

        var secondService = CreateService(database.Path, new Migration001InitialSchema());
        await secondService.InitializeAsync();
        Assert.Equal(1, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM schema_migrations"));
    }

    [Fact]
    public async Task RequiredPragmasAreEnabled()
    {
        await using var database = await TestDatabase.CreateAsync();
        var connection = await database.Service.GetConnectionAsync();

        Assert.Equal(1, await connection.ExecuteScalarAsync<int>("PRAGMA foreign_keys"));
        Assert.Equal(DatabaseConstants.BusyTimeoutMilliseconds, await connection.ExecuteScalarAsync<int>("PRAGMA busy_timeout"));
        Assert.Equal("wal", (await connection.ExecuteScalarAsync<string>("PRAGMA journal_mode")).ToLowerInvariant());
    }

    [Fact]
    public async Task OwnedRowsCascadeThroughProjectElementPartAndAssignment()
    {
        await using var database = await TestDatabase.CreateAsync();
        var connection = await database.Service.GetConnectionAsync();
        await InsertGraphAsync(connection);

        await connection.ExecuteAsync("DELETE FROM projects WHERE id = 'project'");

        Assert.Equal(0, await CountAsync(connection, "furniture_elements"));
        Assert.Equal(0, await CountAsync(connection, "parts"));
        Assert.Equal(0, await CountAsync(connection, "edge_band_assignments"));
        Assert.Equal(1, await CountAsync(connection, "materials"));
        Assert.Equal(1, await CountAsync(connection, "edge_bands"));
    }

    [Fact]
    public async Task ElementAndPartDeletesCascadeAtTheirOwnBoundaries()
    {
        await using var database = await TestDatabase.CreateAsync();
        var connection = await database.Service.GetConnectionAsync();
        await InsertGraphAsync(connection);
        await connection.ExecuteAsync("DELETE FROM parts WHERE id = 'part'");
        Assert.Equal(0, await CountAsync(connection, "edge_band_assignments"));

        await InsertPartAndAssignmentAsync(connection, "part2", "assignment2");
        await connection.ExecuteAsync("DELETE FROM furniture_elements WHERE id = 'element'");
        Assert.Equal(0, await CountAsync(connection, "parts"));
        Assert.Equal(0, await CountAsync(connection, "edge_band_assignments"));
    }

    [Fact]
    public async Task ReferencedCatalogRowsAndDuplicateRelationshipsAreRejected()
    {
        await using var database = await TestDatabase.CreateAsync();
        var connection = await database.Service.GetConnectionAsync();
        await InsertGraphAsync(connection);
        await connection.ExecuteAsync("INSERT INTO project_materials(project_id, material_id) VALUES ('project','material')");

        await Assert.ThrowsAsync<SQLiteException>(() => connection.ExecuteAsync("DELETE FROM materials WHERE id = 'material'"));
        await Assert.ThrowsAsync<SQLiteException>(() => connection.ExecuteAsync("DELETE FROM edge_bands WHERE id = 'edge-band'"));
        await Assert.ThrowsAsync<SQLiteException>(() => connection.ExecuteAsync("INSERT INTO project_materials(project_id, material_id) VALUES ('project','material')"));
        await Assert.ThrowsAsync<SQLiteException>(() => connection.ExecuteAsync("INSERT INTO edge_band_assignments(id,part_id,side,edge_band_id,created_at,updated_at) VALUES ('duplicate','part','top','edge-band',?,?)", Now, Now));
    }

    [Theory]
    [InlineData("quantity", 0, 100, 100)]
    [InlineData("length", 1, 0, 100)]
    [InlineData("width", 1, 100, 0)]
    public async Task InvalidPartMeasurementsAreRejected(string _, int quantity, decimal length, decimal width)
    {
        await using var database = await TestDatabase.CreateAsync();
        var connection = await database.Service.GetConnectionAsync();
        await InsertParentsAsync(connection);
        await Assert.ThrowsAsync<SQLiteException>(() => connection.ExecuteAsync("INSERT INTO parts(id,furniture_element_id,name,quantity,length_mm,width_mm,material_id,created_at,updated_at) VALUES ('bad','element','Bad',?,?,?,?,?,?)", quantity, length, width, "material", Now, Now));
    }

    [Fact]
    public async Task InvalidCatalogThicknessAndCanonicalValuesAreRejected()
    {
        await using var database = await TestDatabase.CreateAsync();
        var connection = await database.Service.GetConnectionAsync();
        await Assert.ThrowsAsync<SQLiteException>(() => connection.ExecuteAsync("INSERT INTO materials(id,name,type,thickness_mm,created_at,updated_at) VALUES ('bad','Bad','chipboard',0,?,?)", Now, Now));
        await Assert.ThrowsAsync<SQLiteException>(() => connection.ExecuteAsync("INSERT INTO edge_bands(id,name,type,thickness_mm,created_at,updated_at) VALUES ('bad','Bad','abs',0,?,?)", Now, Now));
        await Assert.ThrowsAsync<SQLiteException>(() => connection.ExecuteAsync("INSERT INTO materials(id,name,type,thickness_mm,created_at,updated_at) VALUES ('bad-type','Bad','Iverica',18,?,?)", Now, Now));
    }

    [Fact]
    public async Task FailedMigrationRollsBackAndIsNotMarkedApplied()
    {
        var path = Path.Combine(Path.GetTempPath(), $"fca-{Guid.NewGuid():N}.db3");
        try
        {
            var connection = new SQLiteAsyncConnection(path);
            var runner = new MigrationRunner(new[] { new FailingMigration() });
            await Assert.ThrowsAsync<InvalidOperationException>(() => runner.RunAsync(connection));
            Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM schema_migrations WHERE version = 2"));
            Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='should_rollback'"));
            await connection.CloseAsync();
        }
        finally { DeleteDatabaseFiles(path); }
    }

    private static string Now => "2026-08-22T10:30:00.000Z";
    private static Task<int> CountAsync(SQLiteAsyncConnection connection, string table) => connection.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM {table}");

    private static DatabaseService CreateService(string path, params IDatabaseMigration[] migrations) =>
        new(path, new MigrationRunner(migrations), NullLogger<DatabaseService>.Instance);

    private static async Task InsertParentsAsync(SQLiteAsyncConnection connection)
    {
        await connection.ExecuteAsync("INSERT INTO projects(id,name,created_at,updated_at) VALUES ('project','Project',?,?)", Now, Now);
        await connection.ExecuteAsync("INSERT INTO furniture_elements(id,project_id,name,created_at,updated_at) VALUES ('element','project','Element',?,?)", Now, Now);
        await connection.ExecuteAsync("INSERT INTO materials(id,name,type,thickness_mm,created_at,updated_at) VALUES ('material','Material','chipboard',18,?,?)", Now, Now);
    }

    private static async Task InsertGraphAsync(SQLiteAsyncConnection connection)
    {
        await InsertParentsAsync(connection);
        await connection.ExecuteAsync("INSERT INTO edge_bands(id,name,type,thickness_mm,created_at,updated_at) VALUES ('edge-band','Edge','abs',1,?,?)", Now, Now);
        await InsertPartAndAssignmentAsync(connection, "part", "assignment");
    }

    private static async Task InsertPartAndAssignmentAsync(SQLiteAsyncConnection connection, string partId, string assignmentId)
    {
        await connection.ExecuteAsync("INSERT INTO parts(id,furniture_element_id,name,quantity,length_mm,width_mm,material_id,created_at,updated_at) VALUES (?, 'element','Part',1,100,50,'material',?,?)", partId, Now, Now);
        await connection.ExecuteAsync("INSERT INTO edge_band_assignments(id,part_id,side,edge_band_id,created_at,updated_at) VALUES (?,?,'top','edge-band',?,?)", assignmentId, partId, Now, Now);
    }

    private static void DeleteDatabaseFiles(string path)
    {
        foreach (var suffix in new[] { "", "-wal", "-shm" })
            if (File.Exists(path + suffix)) File.Delete(path + suffix);
    }

    private sealed class FailingMigration : IDatabaseMigration
    {
        public int Version => 2;
        public void Apply(SQLiteConnection connection)
        {
            connection.Execute("CREATE TABLE should_rollback (id INTEGER PRIMARY KEY)");
            throw new InvalidOperationException("Expected migration failure.");
        }
    }

    private sealed class TestDatabase : IAsyncDisposable
    {
        private TestDatabase(string path, DatabaseService service) { Path = path; Service = service; }
        public string Path { get; }
        public DatabaseService Service { get; }

        public static async Task<TestDatabase> CreateAsync()
        {
            var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"fca-{Guid.NewGuid():N}.db3");
            var database = new TestDatabase(path, CreateService(path, new Migration001InitialSchema()));
            await database.Service.InitializeAsync();
            return database;
        }

        public async ValueTask DisposeAsync()
        {
            var connection = await Service.GetConnectionAsync();
            await connection.CloseAsync();
            DeleteDatabaseFiles(Path);
        }
    }
}
