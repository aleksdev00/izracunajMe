using System.Net.Http.Json;
using System.Text.Json;

namespace FurnitureCuttingAssistant.Services.Updates;

public sealed class HttpManifestUpdateSource : IUpdateSource
{
    private readonly HttpClient httpClient;
    private readonly Uri manifestUri;

    public HttpManifestUpdateSource(HttpClient httpClient, Uri manifestUri)
    {
        this.httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        this.manifestUri = manifestUri?.Scheme == Uri.UriSchemeHttps
            ? manifestUri
            : throw new ArgumentException("Update manifest URL must use HTTPS.", nameof(manifestUri));
    }
    public async Task<UpdateManifest> GetLatestAsync(CancellationToken cancellationToken = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        try
        {
            return await httpClient.GetFromJsonAsync<UpdateManifest>(manifestUri, timeout.Token).ConfigureAwait(false)
                ?? throw new InvalidDataException("Update manifest is empty.");
        }
        catch (JsonException exception) { throw new InvalidDataException("Update manifest is malformed.", exception); }
    }
}
