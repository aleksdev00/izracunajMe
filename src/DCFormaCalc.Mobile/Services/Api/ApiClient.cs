using System.Net.Http.Headers;
using System.Net.Http.Json;
using DCFormaCalc.Mobile.Services.Auth;

namespace DCFormaCalc.Mobile.Services.Api;

public sealed record ApiHealthResult(
    bool IsReachable,
    string Status,
    string? Service,
    string? Version,
    string? ErrorMessage = null);

public interface IApiClient
{
    Task<ApiHealthResult> CheckHealthAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// HTTP client communicating exclusively with the DCFormaCalc ASP.NET Core Web API.
/// </summary>
public sealed class ApiClient(
    HttpClient httpClient,
    IAuthTokenStore tokenStore) : IApiClient
{
    public async Task<ApiHealthResult> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
            string? token = await tokenStore.GetAccessTokenAsync();
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ApiHealthResult(
                    false,
                    "Unavailable",
                    null,
                    null,
                    $"HTTP {(int)response.StatusCode} ({response.ReasonPhrase})");
            }

            HealthPayload? payload = await response.Content.ReadFromJsonAsync<HealthPayload>(cancellationToken: cancellationToken);
            return new ApiHealthResult(
                true,
                payload?.Status ?? "Healthy",
                payload?.Service,
                payload?.Version);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return new ApiHealthResult(false, "Offline", null, null, ex.Message);
        }
    }

    private sealed record HealthPayload(string? Status, string? Service, string? Version);
}
