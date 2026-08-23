using FurnitureCuttingAssistant.Services;
using FurnitureCuttingAssistant.Services.Updates;

namespace FurnitureCuttingAssistant.Tests;

public sealed class UpdateServiceTests
{
    [Fact]
    public async Task Same_version_has_no_update()
    {
        var result = await Service(new("1.0.0", 1, "https://example.test/app.apk", "Notes")).CheckAsync();
        Assert.False(result.IsUpdateAvailable);
        Assert.Equal("Notes", result.ReleaseNotes);
    }

    [Fact]
    public async Task Newer_semantic_version_and_version_code_is_available_and_preserves_notes()
    {
        var result = await Service(new("1.0.1", 2, "https://example.test/app.apk", "Popravke")).CheckAsync();
        Assert.True(result.IsUpdateAvailable);
        Assert.Equal("1.0.1", result.LatestVersion);
        Assert.Equal("Popravke", result.ReleaseNotes);
        Assert.Equal(new Uri("https://example.test/app.apk"), result.DownloadUri);
    }

    [Theory]
    [InlineData("not-version", 2, "https://example.test/app.apk")]
    [InlineData("1.0.1", 2, "")]
    [InlineData("1.0.1", 2, "file:///app.apk")]
    public async Task Malformed_manifest_or_missing_APK_URL_is_controlled(string version, int code, string url) =>
        await Assert.ThrowsAsync<InvalidDataException>(() => Service(new(version, code, url, null)).CheckAsync());

    [Fact]
    public async Task Network_failure_is_propagated_as_controlled_service_failure() =>
        await Assert.ThrowsAsync<HttpRequestException>(() => new UpdateService(new ThrowingSource(), new VersionProvider()).CheckAsync());

    [Fact]
    public async Task Version_code_must_also_advance()
    {
        var result = await Service(new("1.0.1", 1, "https://example.test/app.apk", null)).CheckAsync();
        Assert.False(result.IsUpdateAvailable);
    }

    private static UpdateService Service(UpdateManifest manifest) => new(new FakeSource(manifest), new VersionProvider());
    private sealed class FakeSource(UpdateManifest manifest) : IUpdateSource { public Task<UpdateManifest> GetLatestAsync(CancellationToken cancellationToken = default) => Task.FromResult(manifest); }
    private sealed class ThrowingSource : IUpdateSource { public Task<UpdateManifest> GetLatestAsync(CancellationToken cancellationToken = default) => Task.FromException<UpdateManifest>(new HttpRequestException("offline")); }
    private sealed class VersionProvider : IAppVersionProvider { public string Version => "1.0.0"; public int VersionCode => 1; }
}
