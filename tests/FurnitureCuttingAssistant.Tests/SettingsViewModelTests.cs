using FurnitureCuttingAssistant.Features.Settings;
using FurnitureCuttingAssistant.Services;
using FurnitureCuttingAssistant.Services.Backup;
using FurnitureCuttingAssistant.Services.Updates;
using FurnitureCuttingAssistant.Core.Application.Models;
using FurnitureCuttingAssistant.Core.Application.Services;

namespace FurnitureCuttingAssistant.Tests;

public sealed class SettingsViewModelTests
{
    [Fact]
    public void Version_display_comes_from_metadata_provider()
    {
        var fixture = new Fixture();
        Assert.Equal("Verzija 7.8.9", fixture.ViewModel.VersionDisplay);
    }

    [Fact]
    public async Task Document_profile_can_be_saved_and_edited_from_settings()
    {
        var fixture = new Fixture();
        fixture.ViewModel.DocumentDisplayName = "DC Forma";
        fixture.ViewModel.PdfMeasurementUnitIndex = 1;
        await fixture.ViewModel.SaveDocumentProfileAsync();
        Assert.Equal(new DocumentProfile("DC Forma", PdfMeasurementUnit.Millimetres), fixture.Profile.Value);
        fixture.ViewModel.DocumentDisplayName = "Petar Petrović";
        await fixture.ViewModel.SaveDocumentProfileAsync();
        Assert.Equal("Petar Petrović", fixture.Profile.Value.DocumentDisplayName);
    }

    [Fact]
    public async Task Backup_action_invokes_service_and_native_share()
    {
        var fixture = new Fixture();
        await fixture.ViewModel.CreateBackupAsync();
        Assert.Equal(1, fixture.Backups.CreateCalls);
        Assert.Equal(fixture.Backups.BackupPath, fixture.Platform.SharedPath);
    }

    [Fact]
    public async Task Restore_validates_before_confirmation_and_only_restores_when_confirmed()
    {
        var fixture = new Fixture();
        fixture.Platform.PickedPath = "selected.zip";
        fixture.Platform.ConfirmRestore = true;
        await fixture.ViewModel.RestoreBackupAsync();
        Assert.Equal(new[] { "validate", "restore" }, fixture.Backups.Calls);
        Assert.True(fixture.Platform.ResetCalled);
    }

    [Theory]
    [InlineData(false, "Koristiš najnoviju verziju.", false)]
    [InlineData(true, null, true)]
    public async Task Update_check_maps_no_update_and_available_update(bool available, string? message, bool opens)
    {
        var fixture = new Fixture();
        fixture.Updates.Result = new("7.8.9", available ? "8.0.0" : "7.8.9", available, "Notes", new Uri("https://example.test/app.apk"));
        fixture.Platform.AcceptUpdate = true;
        await fixture.ViewModel.CheckForUpdatesAsync();
        Assert.Equal(message, fixture.Platform.LastMessage);
        Assert.Equal(opens, fixture.Platform.DownloadCalled);
    }

    [Fact]
    public async Task Update_failure_maps_to_controlled_message()
    {
        var fixture = new Fixture(); fixture.Updates.Throw = true;
        await fixture.ViewModel.CheckForUpdatesAsync();
        Assert.Equal("Ažuriranja trenutno nije moguće proveriti.", fixture.Platform.LastMessage);
    }

    private sealed class Fixture
    {
        public FakeBackup Backups { get; } = new(); public FakeUpdates Updates { get; } = new(); public FakePlatform Platform { get; } = new();
        public SettingsViewModel ViewModel { get; }
        public FakeDocumentProfile Profile { get; } = new();
        public Fixture() => ViewModel = new(Backups, Updates, new VersionProvider(), Platform, Profile);
    }
    private sealed class VersionProvider : IAppVersionProvider { public string Version => "7.8.9"; public int VersionCode => 42; }
    private sealed class FakeBackup : IBackupService
    {
        public string BackupPath { get; } = Path.Combine(Path.GetTempPath(), "settings-backup.zip"); public int CreateCalls; public List<string> Calls { get; } = [];
        public Task<string> CreateBackupAsync(string appVersion, DateTimeOffset? createdAt = null, CancellationToken cancellationToken = default) { CreateCalls++; return Task.FromResult(BackupPath); }
        public Task<BackupValidationResult> ValidateAsync(string backupPath, CancellationToken cancellationToken = default) { Calls.Add("validate"); var path = Path.GetTempFileName(); return Task.FromResult(new BackupValidationResult(path, new(1,"1",DateTimeOffset.UtcNow,1))); }
        public Task RestoreAsync(string backupPath, CancellationToken cancellationToken = default) { Calls.Add("restore"); return Task.CompletedTask; }
    }
    private sealed class FakeUpdates : IUpdateService
    {
        public bool Throw; public UpdateCheckResult Result = new("7.8.9","7.8.9",false,null,new Uri("https://example.test/app.apk"));
        public Task<UpdateCheckResult> CheckAsync(CancellationToken cancellationToken = default) => Throw ? Task.FromException<UpdateCheckResult>(new HttpRequestException()) : Task.FromResult(Result);
        public Task<UpdateInstallStatus> DownloadAndInstallAsync(UpdateCheckResult update, IProgress<double>? progress = null, CancellationToken cancellationToken = default) => Task.FromResult(UpdateInstallStatus.InstallerOpened);
    }
    private sealed class FakePlatform : ISettingsPlatformService
    {
        public string? SharedPath, PickedPath, LastMessage; public bool ConfirmRestore, AcceptUpdate, ResetCalled, DownloadCalled;
        public Task ShareFileAsync(string path, CancellationToken cancellationToken = default) { SharedPath=path; return Task.CompletedTask; }
        public Task<string?> PickBackupAsync(CancellationToken cancellationToken = default) => Task.FromResult(PickedPath);
        public Task<bool> ConfirmRestoreAsync() => Task.FromResult(ConfirmRestore);
        public Task ShowMessageAsync(string title, string message, string cancel = "U redu") { LastMessage=message; return Task.CompletedTask; }
        public Task<bool> ShowUpdateAsync(string version, string? releaseNotes) => Task.FromResult(AcceptUpdate);
        public Task DownloadAndInstallUpdateAsync(UpdateCheckResult update, CancellationToken cancellationToken = default) { DownloadCalled=true; return Task.CompletedTask; }
        public Task ResetAfterRestoreAsync() { ResetCalled=true; return Task.CompletedTask; }
    }
    private sealed class FakeDocumentProfile : IDocumentProfileService
    {
        public DocumentProfile Value { get; private set; } = new(string.Empty, PdfMeasurementUnit.Centimetres);
        public DocumentProfile Get() => Value;
        public void Save(DocumentProfile profile) => Value = profile;
    }
}
