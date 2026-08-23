using System.Net;
using System.Security.Cryptography;
using FurnitureCuttingAssistant.Services;
using FurnitureCuttingAssistant.Services.Updates;

namespace FurnitureCuttingAssistant.Tests;

public sealed class UpdateServiceTests : IDisposable
{
    private readonly string cache = Path.Combine(Path.GetTempPath(), "update-tests-" + Guid.NewGuid().ToString("N"));

    [Fact] public async Task Same_version_code_has_no_update() => Assert.False((await Service(new UpdateManifest("9.0.0", 1, Https, "Notes")).CheckAsync()).IsUpdateAvailable);
    [Fact] public async Task Version_code_is_authoritative_even_if_display_version_is_lower() => Assert.True((await Service(new UpdateManifest("0.9.0", 2, Https, "Notes")).CheckAsync()).IsUpdateAvailable);
    [Fact] public async Task Newer_version_preserves_plain_text_notes() { var r = await Service(new UpdateManifest("1.0.1", 2, Https, "Popravke")).CheckAsync(); Assert.True(r.IsUpdateAvailable); Assert.Equal("Popravke", r.ReleaseNotes); }
    [Theory]
    [InlineData("not-version", 2, "https://example.test/app.apk")]
    [InlineData("1.0.1", 2, "")]
    [InlineData("1.0.1", 2, "http://example.test/app.apk")]
    [InlineData("1.0.1", 2, "file:///app.apk")]
    public async Task Invalid_manifest_or_non_https_url_is_rejected(string version, int code, string url) => await Assert.ThrowsAsync<InvalidDataException>(() => Service(new UpdateManifest(version, code, url, null)).CheckAsync());
    [Fact] public async Task Network_failure_is_propagated() => await Assert.ThrowsAsync<HttpRequestException>(() => Service(new ThrowingSource()).CheckAsync());
    [Fact] public async Task Malformed_hash_is_rejected() => await Assert.ThrowsAsync<InvalidDataException>(() => Service(new UpdateManifest("1.0.1", 2, Https, null, Sha256: "xyz")).CheckAsync());

    [Fact]
    public async Task Download_success_and_matching_hash_invokes_installer()
    {
        var bytes = ApkBytes(); var installer = new FakeInstaller();
        var service = Service(new("1.0.1", 2, Https, null, Sha256: Convert.ToHexString(SHA256.HashData(bytes))), bytes, installer);
        var result = await service.CheckAsync();
        Assert.Equal(UpdateInstallStatus.InstallerOpened, await service.DownloadAndInstallAsync(result));
        Assert.Equal(1, installer.Calls); Assert.True(File.Exists(installer.Path));
    }

    [Fact]
    public async Task Hash_mismatch_deletes_partial_and_never_invokes_installer()
    {
        var installer = new FakeInstaller(); var service = Service(new("1.0.1", 2, Https, null, Sha256: new string('A', 64)), ApkBytes(), installer);
        await Assert.ThrowsAsync<UpdateHashMismatchException>(() => service.DownloadAndInstallAsync(service.CheckAsync().Result));
        Assert.Equal(0, installer.Calls); Assert.Empty(Directory.GetFiles(cache, "*.partial"));
    }

    [Fact]
    public async Task Interrupted_download_cleans_partial_and_preserves_unrelated_app_data()
    {
        Directory.CreateDirectory(cache); var data = Path.Combine(cache, "database.db3"); await File.WriteAllTextAsync(data, "sqlite-data");
        var service = Service(new("1.0.1", 2, Https, null), handler: new ThrowingHandler());
        var result = await service.CheckAsync();
        await Assert.ThrowsAnyAsync<Exception>(() => service.DownloadAndInstallAsync(result));
        Assert.Empty(Directory.GetFiles(cache, "*.partial")); Assert.Equal("sqlite-data", await File.ReadAllTextAsync(data));
    }

    private const string Https = "https://example.test/app.apk";
    private static byte[] ApkBytes() => [(byte)'P', (byte)'K', 3, 4, 1, 2, 3, 4];
    private UpdateService Service(UpdateManifest manifest, byte[]? bytes = null, FakeInstaller? installer = null, HttpMessageHandler? handler = null) =>
        new(new FakeSource(manifest), new VersionProvider(), new HttpClient(handler ?? new BytesHandler(bytes ?? ApkBytes())), installer ?? new FakeInstaller(), cache);
    private UpdateService Service(IUpdateSource source) => new(source, new VersionProvider(), new HttpClient(new BytesHandler(ApkBytes())), new FakeInstaller(), cache);
    public void Dispose() { if (Directory.Exists(cache)) Directory.Delete(cache, true); }

    private sealed class FakeSource(UpdateManifest manifest) : IUpdateSource { public Task<UpdateManifest> GetLatestAsync(CancellationToken cancellationToken = default) => Task.FromResult(manifest); }
    private sealed class ThrowingSource : IUpdateSource { public Task<UpdateManifest> GetLatestAsync(CancellationToken cancellationToken = default) => Task.FromException<UpdateManifest>(new HttpRequestException("offline")); }
    private sealed class VersionProvider : IAppVersionProvider { public string Version => "1.0.0"; public int VersionCode => 1; }
    private sealed class FakeInstaller : IAppUpdateInstaller { public int Calls; public string? Path; public Task<UpdateInstallStatus> OpenInstallerAsync(string apkPath, CancellationToken cancellationToken = default) { Calls++; Path=apkPath; return Task.FromResult(UpdateInstallStatus.InstallerOpened); } public Task OpenUnknownSourcesSettingsAsync(CancellationToken cancellationToken = default) => Task.CompletedTask; }
    private sealed class BytesHandler(byte[] bytes) : HttpMessageHandler { protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) }); }
    private sealed class ThrowingHandler : HttpMessageHandler { protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new BrokenStream()) }); }
    private sealed class BrokenStream : Stream { public override bool CanRead=>true; public override bool CanSeek=>false; public override bool CanWrite=>false; public override long Length=>throw new NotSupportedException(); public override long Position { get=>0; set=>throw new NotSupportedException(); } public override int Read(byte[] buffer,int offset,int count)=>throw new IOException("broken"); public override ValueTask<int> ReadAsync(Memory<byte> buffer,CancellationToken cancellationToken=default)=>ValueTask.FromException<int>(new IOException("broken")); public override void Flush(){} public override long Seek(long offset,SeekOrigin origin)=>throw new NotSupportedException(); public override void SetLength(long value)=>throw new NotSupportedException(); public override void Write(byte[] buffer,int offset,int count)=>throw new NotSupportedException(); }
}
