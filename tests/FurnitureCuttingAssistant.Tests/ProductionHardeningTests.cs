using System.IO.Compression;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Validation;
using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Migrations;
using FurnitureCuttingAssistant.Features.Shared.Presentation;
using FurnitureCuttingAssistant.Services.Backup;
using Microsoft.Extensions.Logging.Abstractions;
using SQLite;
using System.Diagnostics;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Data.Repositories;
using FurnitureCuttingAssistant.Services;
using FurnitureCuttingAssistant.Core.Application.Models;
using PdfSharp.Pdf.IO;
using Xunit.Abstractions;

namespace FurnitureCuttingAssistant.Tests;

public sealed class ProductionHardeningTests
{
    private readonly ITestOutputHelper output;
    public ProductionHardeningTests(ITestOutputHelper output) => this.output = output;
    [Fact]
    public void Dirty_state_only_changes_when_authoritative_fingerprint_changes()
    {
        var tracker = new DirtyStateTracker();
        tracker.Accept("name|100|50|edge-a");
        Assert.False(tracker.IsDirty("name|100|50|edge-a"));
        Assert.True(tracker.IsDirty("name|100|50|edge-b"));
        tracker.Accept("name|100|50|edge-b");
        Assert.False(tracker.IsDirty("name|100|50|edge-b"));
    }

    [Fact]
    public void Technical_limits_reject_overflow_inputs_without_restricting_normal_dimensions()
    {
        var normal = new Part { Name = "Stranica", Quantity = 500, Length = 600.5m, Width = 400m, MaterialId = Guid.NewGuid() };
        Assert.True(PartValidator.Validate(normal).IsValid);
        normal.Quantity = ProductionInputLimits.Quantity + 1;
        normal.Length = ProductionInputLimits.DimensionMillimetres + 1;
        Assert.False(PartValidator.Validate(normal).IsValid);
    }

    [Fact]
    public async Task Newer_database_version_is_rejected_without_modifying_it()
    {
        var path = Path.Combine(Path.GetTempPath(), $"newer-db-{Guid.NewGuid():N}.db3");
        var raw = new SQLiteAsyncConnection(path);
        await raw.ExecuteAsync("CREATE TABLE schema_migrations(version INTEGER PRIMARY KEY, applied_at TEXT NOT NULL)");
        await raw.ExecuteAsync("INSERT INTO schema_migrations VALUES (999, 'future')");
        await raw.CloseAsync();
        var db = new DatabaseService(path, new MigrationRunner([new Migration001InitialSchema(), new Migration002OptionalElementDepth(), new Migration003ProjectArchive()]), NullLogger<DatabaseService>.Instance);
        try
        {
            var error = await Assert.ThrowsAsync<UnsupportedDatabaseVersionException>(() => db.InitializeAsync());
            Assert.Equal(999, error.ActualVersion);
            raw = new SQLiteAsyncConnection(path, SQLiteOpenFlags.ReadOnly);
            Assert.Equal(999, await raw.ExecuteScalarAsync<int>("SELECT version FROM schema_migrations"));
            await raw.CloseAsync();
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    [Theory]
    [InlineData("../database/furniture_cutting.db3")]
    [InlineData("/database/furniture_cutting.db3")]
    [InlineData("database\\furniture_cutting.db3")]
    public async Task Unsafe_or_unexpected_backup_paths_are_rejected(string maliciousName)
    {
        var directory = Path.Combine(Path.GetTempPath(), $"backup-security-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "malicious.zip");
        using (var archive = ZipFile.Open(path, ZipArchiveMode.Create))
        {
            archive.CreateEntry(maliciousName);
            archive.CreateEntry(BackupService.MetadataEntryName);
            archive.CreateEntry(BackupService.DatabaseEntryName);
        }
        var fake = new UnusedDatabase(Path.Combine(directory, "live.db3"));
        var service = new BackupService(fake, directory, NullLogger<BackupService>.Instance);
        try { await Assert.ThrowsAsync<InvalidBackupException>(() => service.ValidateAsync(path)); }
        finally { Directory.Delete(directory, true); }
    }

    [Fact]
    public async Task Large_project_pdf_backup_restore_and_reopen_workflow()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"production-stress-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory); var path = Path.Combine(directory, DatabaseConstants.FileName);
        var db = new DatabaseService(path, new MigrationRunner([new Migration001InitialSchema(), new Migration002OptionalElementDepth(), new Migration003ProjectArchive()]), NullLogger<DatabaseService>.Instance);
        try
        {
            await db.InitializeAsync(); var watch = Stopwatch.StartNew(); const string now = "2026-08-24T00:00:00.000Z";
            var projectId = Guid.NewGuid(); var materials = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).ToArray();
            var bands = Enumerable.Range(0, 3).Select(_ => Guid.NewGuid()).ToArray(); var elements = Enumerable.Range(0, 30).Select(_ => Guid.NewGuid()).ToArray();
            await db.RunInTransactionAsync(tx =>
            {
                tx.Execute("INSERT INTO projects(id,name,note,created_at,updated_at) VALUES(?,'Stress','large',?,?)", projectId.ToString("D"), now, now);
                for (var m = 0; m < 5; m++) { tx.Execute("INSERT INTO materials(id,name,type,thickness_mm,created_at,updated_at) VALUES(?,?,'chipboard',18,?,?)", materials[m].ToString("D"), $"Material {m}", now, now); tx.Execute("INSERT INTO project_materials(project_id,material_id) VALUES(?,?)", projectId.ToString("D"), materials[m].ToString("D")); }
                for (var b = 0; b < 3; b++) tx.Execute("INSERT INTO edge_bands(id,name,type,thickness_mm,created_at,updated_at) VALUES(?,?,'abs',1,?,?)", bands[b].ToString("D"), $"Band {b}", now, now);
                for (var e = 0; e < 30; e++) tx.Execute("INSERT INTO furniture_elements(id,project_id,name,width_mm,height_mm,depth_mm,sort_order,created_at,updated_at) VALUES(?,?,?,600,700,500,?,?,?)", elements[e].ToString("D"), projectId.ToString("D"), $"Element {e}", e, now, now);
                for (var i = 0; i < 500; i++) { var part = Guid.NewGuid(); tx.Execute("INSERT INTO parts(id,furniture_element_id,name,quantity,length_mm,width_mm,material_id,sort_order,created_at,updated_at) VALUES(?,?,?,?,?,?,?,?,?,?)", part.ToString("D"), elements[i % 30].ToString("D"), $"Part {i}", i % 5 + 1, 300 + i % 700, 200 + i % 400, materials[i % 5].ToString("D"), i, now, now); tx.Execute("INSERT INTO edge_band_assignments(id,part_id,side,edge_band_id,created_at,updated_at) VALUES(?,?,'top',?,?,?)", Guid.NewGuid().ToString("D"), part.ToString("D"), bands[i % 3].ToString("D"), now, now); }
            });
            output.WriteLine($"Seed 30 elements / 500 parts: {watch.ElapsedMilliseconds} ms"); watch.Restart();
            var repository = new FinalPartsListRepository(db); var final = (await new FinalPartsListService(repository).ComposeAsync(projectId))!;
            var summary = (await new ProjectProductionSummaryService(repository).GetAsync(projectId))!;
            Assert.Equal(30, final.ElementCount); Assert.Equal(500, final.DistinctPartCount); Assert.Equal(1500, final.TotalPieceCount); output.WriteLine($"Final list and summary: {watch.ElapsedMilliseconds} ms"); watch.Restart();
            var font = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "OpenSans-Regular.ttf"));
            var pdf = await new PdfExportService(_ => Task.FromResult(font)).ExportAsync(final, summary, new DocumentProfile("Radionica", PdfMeasurementUnit.Millimetres), directory);
            using (var document = PdfReader.Open(pdf, PdfDocumentOpenMode.Import)) Assert.True(document.PageCount > 1);
            Assert.True(new FileInfo(pdf).Length is > 1_000 and < 50_000_000); output.WriteLine($"PDF: {watch.ElapsedMilliseconds} ms, {new FileInfo(pdf).Length} bytes"); watch.Restart();
            var backupService = new BackupService(db, directory, NullLogger<BackupService>.Instance); var backup = await backupService.CreateBackupAsync("1.0.4");
            await (await db.GetConnectionAsync()).ExecuteAsync("DELETE FROM projects"); Assert.Equal(0, await (await db.GetConnectionAsync()).ExecuteScalarAsync<int>("SELECT COUNT(*) FROM parts"));
            await backupService.RestoreAsync(backup); var reopened = await db.GetConnectionAsync();
            Assert.Equal(30, await reopened.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM furniture_elements")); Assert.Equal(500, await reopened.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM parts")); Assert.Equal(500, await reopened.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM edge_band_assignments"));
            Assert.Equal("ok", await db.QuickCheckAsync()); output.WriteLine($"Backup/mutate/restore/reopen: {watch.ElapsedMilliseconds} ms");
        }
        finally { try { await (await db.GetConnectionAsync()).CloseAsync(); } catch { } Directory.Delete(directory, true); }
    }

    private sealed class UnusedDatabase(string path) : IDatabaseService
    {
        public string DatabasePath => path;
        public Task InitializeAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<SQLiteAsyncConnection> GetConnectionAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task RunInTransactionAsync(Action<SQLiteConnection> operation, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task CreateConsistentSnapshotAsync(string destinationPath, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task ReplaceDatabaseAsync(string validatedDatabasePath, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
