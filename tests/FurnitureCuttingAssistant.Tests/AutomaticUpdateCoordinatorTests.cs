using FurnitureCuttingAssistant.Services;
using FurnitureCuttingAssistant.Services.Updates;
using Microsoft.Extensions.Logging.Abstractions;

namespace FurnitureCuttingAssistant.Tests;

public sealed class AutomaticUpdateCoordinatorTests
{
    [Fact]
    public async Task Automatic_check_runs_once_and_later_suppresses_repeat()
    {
        var updates = new FakeUpdates(true); var platform = new FakePlatform { Accept = false }; var coordinator = Coordinator(updates, platform);
        await coordinator.CheckOnceAsync(); await coordinator.CheckOnceAsync();
        Assert.Equal(1, updates.CheckCalls); Assert.Equal(1, platform.PromptCalls); Assert.Equal(0, platform.DownloadCalls);
    }

    [Fact]
    public async Task No_prompt_for_same_version_or_network_failure()
    {
        var platform = new FakePlatform(); await Coordinator(new FakeUpdates(false), platform).CheckOnceAsync();
        await Coordinator(new FakeUpdates(false) { Throw = true }, platform).CheckOnceAsync();
        Assert.Equal(0, platform.PromptCalls);
    }

    [Fact]
    public async Task Newer_version_prompts_and_acceptance_starts_update()
    {
        var platform = new FakePlatform { Accept = true }; await Coordinator(new FakeUpdates(true), platform).CheckOnceAsync();
        Assert.Equal(1, platform.PromptCalls); Assert.Equal(1, platform.DownloadCalls);
    }

    [Fact]
    public async Task Manual_check_remains_independent_after_later()
    {
        var updates = new FakeUpdates(true); var platform = new FakePlatform(); var coordinator = Coordinator(updates, platform);
        await coordinator.CheckOnceAsync(); await updates.CheckAsync();
        Assert.Equal(2, updates.CheckCalls);
    }

    private static AutomaticUpdateCoordinator Coordinator(FakeUpdates updates, FakePlatform platform) =>
        new(updates, platform, NullLogger<AutomaticUpdateCoordinator>.Instance);

    private sealed class FakeUpdates(bool available) : IUpdateService
    {
        public int CheckCalls; public bool Throw;
        public Task<UpdateCheckResult> CheckAsync(CancellationToken cancellationToken = default) { CheckCalls++; return Throw ? Task.FromException<UpdateCheckResult>(new HttpRequestException()) : Task.FromResult(new UpdateCheckResult("1.0.1", available ? "1.0.2" : "1.0.1", 3, available, "Notes", new Uri("https://example.test/app.apk"), null)); }
        public Task<UpdateInstallStatus> DownloadAndInstallAsync(UpdateCheckResult update, IProgress<double>? progress = null, CancellationToken cancellationToken = default) => Task.FromResult(UpdateInstallStatus.InstallerOpened);
    }
    private sealed class FakePlatform : ISettingsPlatformService
    {
        public bool Accept; public int PromptCalls, DownloadCalls;
        public Task<bool> ShowUpdateAsync(string version, string? releaseNotes) { PromptCalls++; return Task.FromResult(Accept); }
        public Task DownloadAndInstallUpdateAsync(UpdateCheckResult update, CancellationToken cancellationToken = default) { DownloadCalls++; return Task.CompletedTask; }
        public Task ShareFileAsync(string path,CancellationToken cancellationToken=default)=>Task.CompletedTask; public Task<string?> PickBackupAsync(CancellationToken cancellationToken=default)=>Task.FromResult<string?>(null); public Task<bool> ConfirmRestoreAsync()=>Task.FromResult(false); public Task ShowMessageAsync(string title,string message,string cancel="U redu")=>Task.CompletedTask; public Task ResetAfterRestoreAsync()=>Task.CompletedTask;
    }
}
