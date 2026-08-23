using System.Net.Http.Json;
using System.Text.Json;

namespace FurnitureCuttingAssistant.Services.Updates;

public sealed class HttpManifestUpdateSource(HttpClient httpClient, Uri manifestUri) : IUpdateSource
{
    public async Task<UpdateManifest> GetLatestAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await httpClient.GetFromJsonAsync<UpdateManifest>(manifestUri, cancellationToken).ConfigureAwait(false)
                ?? throw new InvalidDataException("Update manifest is empty.");
        }
        catch (JsonException exception) { throw new InvalidDataException("Update manifest is malformed.", exception); }
    }
}
