using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DCFormaCalc.Application.Preferences;
using DCFormaCalc.Mobile.Models;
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
    Task<ApiResult<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<ApiResult<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<ApiResult<IReadOnlyList<ProjectSummaryDto>>> GetProjectsAsync(CancellationToken cancellationToken = default);
    Task<ApiResult<ProjectSummaryDto>> GetProjectByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResult<ProjectSummaryDto>> CreateProjectAsync(CreateProjectRequest request, CancellationToken cancellationToken = default);

    // Kitchen endpoints
    Task<ApiResult<IReadOnlyList<KitchenSummaryDto>>> GetKitchensAsync(Guid projectId, CancellationToken cancellationToken = default);
    Task<ApiResult<KitchenSummaryDto>> GetKitchenByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResult<KitchenSummaryDto>> CreateKitchenAsync(Guid projectId, CreateKitchenRequest request, CancellationToken cancellationToken = default);
    Task<ApiResult<KitchenSummaryDto>> UpdateKitchenAsync(Guid id, UpdateKitchenRequest request, CancellationToken cancellationToken = default);

    // Cabinet endpoints
    Task<ApiResult<IReadOnlyList<CabinetSummaryDto>>> GetCabinetsAsync(Guid kitchenId, CancellationToken cancellationToken = default);
    Task<ApiResult<CabinetSummaryDto>> CreateCabinetAsync(Guid kitchenId, CreateCabinetRequest request, CancellationToken cancellationToken = default);
    Task<ApiResult<CabinetSummaryDto>> GetCabinetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResult<IReadOnlyList<CabinetComponentDto>>> GetCabinetComponentsAsync(Guid cabinetId, CancellationToken cancellationToken = default);

    // Blueprint endpoints
    Task<ApiResult<BlueprintDto>> GenerateBlueprintAsync(Guid kitchenId, GenerateBlueprintRequest request, CancellationToken cancellationToken = default);
    Task<ApiResult<string>> GetBlueprintSvgAsync(Guid kitchenId, CancellationToken cancellationToken = default);
    Task<ApiResult<string>> GetBlueprintThreeJsAsync(Guid kitchenId, CancellationToken cancellationToken = default);

    // Cut List endpoints
    Task<ApiResult<CutListDto>> GenerateCutListAsync(Guid kitchenId, GenerateCutListRequest request, CancellationToken cancellationToken = default);
    Task<ApiResult<ExportResultDto>> ExportCutListAsync(Guid kitchenId, ExportCutListRequest request, CancellationToken cancellationToken = default);

    // Preferences endpoints
    Task<ApiResult<DCFormaCalc.Application.Preferences.UserPreferencesDto>> UpdatePreferencesAsync(DCFormaCalc.Application.Preferences.UpdatePreferencesRequest request, CancellationToken cancellationToken = default);
    Task<ApiResult<DCFormaCalc.Application.Preferences.UserPreferencesDto>> GetPreferencesAsync(CancellationToken cancellationToken = default);
}

public sealed class ApiClient(
    HttpClient httpClient,
    IAuthTokenStore tokenStore) : IApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task<ApiHealthResult> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, "/health");
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ApiHealthResult(false, "Unavailable", null, null, $"HTTP {(int)response.StatusCode} ({response.ReasonPhrase})");
            }

            HealthPayload? payload = await response.Content.ReadFromJsonAsync<HealthPayload>(JsonOptions, cancellationToken);
            return new ApiHealthResult(true, payload?.Status ?? "Healthy", payload?.Service, payload?.Version);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return new ApiHealthResult(false, "Offline", null, null, ex.Message);
        }
    }

    public Task<ApiResult<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default) =>
        SendAuthAsync("/api/v1/auth/login", request, cancellationToken);

    public Task<ApiResult<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default) =>
        SendAuthAsync("/api/v1/auth/register", request, cancellationToken);

    public async Task<ApiResult<IReadOnlyList<ProjectSummaryDto>>> GetProjectsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, "/api/v1/projects");
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<IReadOnlyList<ProjectSummaryDto>>(false, null, await ExtractErrorAsync(response));
            }

            List<ProjectSummaryDto>? items = await response.Content.ReadFromJsonAsync<List<ProjectSummaryDto>>(JsonOptions, cancellationToken);
            return new ApiResult<IReadOnlyList<ProjectSummaryDto>>(true, items ?? []);
        }
        catch (Exception ex)
        {
            return new ApiResult<IReadOnlyList<ProjectSummaryDto>>(false, null, ex.Message);
        }
    }

    public async Task<ApiResult<ProjectSummaryDto>> GetProjectByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, $"/api/v1/projects/{id}");
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<ProjectSummaryDto>(false, null, await ExtractErrorAsync(response));
            }

            ProjectSummaryDto? project = await response.Content.ReadFromJsonAsync<ProjectSummaryDto>(JsonOptions, cancellationToken);
            return new ApiResult<ProjectSummaryDto>(true, project);
        }
        catch (Exception ex)
        {
            return new ApiResult<ProjectSummaryDto>(false, null, ex.Message);
        }
    }

    public async Task<ApiResult<ProjectSummaryDto>> CreateProjectAsync(CreateProjectRequest payload, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = await CreateAuthorizedRequestAsync(HttpMethod.Post, "/api/v1/projects");
            request.Content = JsonContent.Create(payload);
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<ProjectSummaryDto>(false, null, await ExtractErrorAsync(response));
            }

            ProjectSummaryDto? created = await response.Content.ReadFromJsonAsync<ProjectSummaryDto>(JsonOptions, cancellationToken);
            return new ApiResult<ProjectSummaryDto>(true, created);
        }
        catch (Exception ex)
        {
            return new ApiResult<ProjectSummaryDto>(false, null, ex.Message);
        }
    }

    // Kitchen endpoints
    public async Task<ApiResult<IReadOnlyList<KitchenSummaryDto>>> GetKitchensAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, $"/api/v1/projects/{projectId}/kitchens");
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<IReadOnlyList<KitchenSummaryDto>>(false, null, await ExtractErrorAsync(response));
            }

            ServiceResultWrapper<List<KitchenSummaryDto>>? wrapper =
                await response.Content.ReadFromJsonAsync<ServiceResultWrapper<List<KitchenSummaryDto>>>(JsonOptions, cancellationToken);
            if (wrapper is null || !wrapper.Succeeded)
            {
                return new ApiResult<IReadOnlyList<KitchenSummaryDto>>(false, null, FormatWrapperError(wrapper));
            }

            return new ApiResult<IReadOnlyList<KitchenSummaryDto>>(true, wrapper.Value ?? []);
        }
        catch (Exception ex)
        {
            return new ApiResult<IReadOnlyList<KitchenSummaryDto>>(false, null, ex.Message);
        }
    }

    public async Task<ApiResult<KitchenSummaryDto>> GetKitchenByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, $"/api/v1/kitchens/{id}");
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<KitchenSummaryDto>(false, null, await ExtractErrorAsync(response));
            }

            KitchenSummaryDto? kitchen = await response.Content.ReadFromJsonAsync<KitchenSummaryDto>(JsonOptions, cancellationToken);
            return new ApiResult<KitchenSummaryDto>(true, kitchen);
        }
        catch (Exception ex)
        {
            return new ApiResult<KitchenSummaryDto>(false, null, ex.Message);
        }
    }

    public async Task<ApiResult<KitchenSummaryDto>> CreateKitchenAsync(Guid projectId, CreateKitchenRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            using var httpRequest = await CreateAuthorizedRequestAsync(HttpMethod.Post, $"/api/v1/projects/{projectId}/kitchens");
            httpRequest.Content = JsonContent.Create(request);
            using HttpResponseMessage response = await httpClient.SendAsync(httpRequest, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<KitchenSummaryDto>(false, null, await ExtractErrorAsync(response));
            }

            ServiceResultWrapper<KitchenSummaryDto>? wrapper =
                await response.Content.ReadFromJsonAsync<ServiceResultWrapper<KitchenSummaryDto>>(JsonOptions, cancellationToken);
            if (wrapper is null || !wrapper.Succeeded)
            {
                return new ApiResult<KitchenSummaryDto>(false, null, FormatWrapperError(wrapper));
            }

            return new ApiResult<KitchenSummaryDto>(true, wrapper.Value);
        }
        catch (Exception ex)
        {
            return new ApiResult<KitchenSummaryDto>(false, null, ex.Message);
        }
    }

    public async Task<ApiResult<KitchenSummaryDto>> UpdateKitchenAsync(Guid id, UpdateKitchenRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            using var httpRequest = await CreateAuthorizedRequestAsync(HttpMethod.Put, $"/api/v1/kitchens/{id}");
            httpRequest.Content = JsonContent.Create(request);
            using HttpResponseMessage response = await httpClient.SendAsync(httpRequest, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<KitchenSummaryDto>(false, null, await ExtractErrorAsync(response));
            }

            KitchenSummaryDto? updated = await response.Content.ReadFromJsonAsync<KitchenSummaryDto>(JsonOptions, cancellationToken);
            return new ApiResult<KitchenSummaryDto>(true, updated);
        }
        catch (Exception ex)
        {
            return new ApiResult<KitchenSummaryDto>(false, null, ex.Message);
        }
    }

    // Cabinet endpoints
    public async Task<ApiResult<IReadOnlyList<CabinetSummaryDto>>> GetCabinetsAsync(Guid kitchenId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, $"/api/v1/kitchens/{kitchenId}/cabinets");
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<IReadOnlyList<CabinetSummaryDto>>(false, null, await ExtractErrorAsync(response));
            }

            ServiceResultWrapper<List<CabinetSummaryDto>>? wrapper =
                await response.Content.ReadFromJsonAsync<ServiceResultWrapper<List<CabinetSummaryDto>>>(JsonOptions, cancellationToken);
            if (wrapper is null || !wrapper.Succeeded)
            {
                return new ApiResult<IReadOnlyList<CabinetSummaryDto>>(false, null, FormatWrapperError(wrapper));
            }

            return new ApiResult<IReadOnlyList<CabinetSummaryDto>>(true, wrapper.Value ?? []);
        }
        catch (Exception ex)
        {
            return new ApiResult<IReadOnlyList<CabinetSummaryDto>>(false, null, ex.Message);
        }
    }

    public async Task<ApiResult<CabinetSummaryDto>> CreateCabinetAsync(Guid kitchenId, CreateCabinetRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            using var httpRequest = await CreateAuthorizedRequestAsync(HttpMethod.Post, $"/api/v1/kitchens/{kitchenId}/cabinets");
            httpRequest.Content = JsonContent.Create(request);
            using HttpResponseMessage response = await httpClient.SendAsync(httpRequest, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<CabinetSummaryDto>(false, null, await ExtractErrorAsync(response));
            }

            ServiceResultWrapper<CabinetSummaryDto>? wrapper =
                await response.Content.ReadFromJsonAsync<ServiceResultWrapper<CabinetSummaryDto>>(JsonOptions, cancellationToken);
            if (wrapper is null || !wrapper.Succeeded)
            {
                return new ApiResult<CabinetSummaryDto>(false, null, FormatWrapperError(wrapper));
            }

            return new ApiResult<CabinetSummaryDto>(true, wrapper.Value);
        }
        catch (Exception ex)
        {
            return new ApiResult<CabinetSummaryDto>(false, null, ex.Message);
        }
    }

    public async Task<ApiResult<CabinetSummaryDto>> GetCabinetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, $"/api/v1/cabinets/{id}");
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<CabinetSummaryDto>(false, null, await ExtractErrorAsync(response));
            }

            CabinetSummaryDto? cabinet = await response.Content.ReadFromJsonAsync<CabinetSummaryDto>(JsonOptions, cancellationToken);
            return new ApiResult<CabinetSummaryDto>(true, cabinet);
        }
        catch (Exception ex)
        {
            return new ApiResult<CabinetSummaryDto>(false, null, ex.Message);
        }
    }

    public async Task<ApiResult<IReadOnlyList<CabinetComponentDto>>> GetCabinetComponentsAsync(Guid cabinetId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, $"/api/v1/cabinets/{cabinetId}/components");
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<IReadOnlyList<CabinetComponentDto>>(false, null, await ExtractErrorAsync(response));
            }

            List<CabinetComponentDto>? items = await response.Content.ReadFromJsonAsync<List<CabinetComponentDto>>(JsonOptions, cancellationToken);
            return new ApiResult<IReadOnlyList<CabinetComponentDto>>(true, items ?? []);
        }
        catch (Exception ex)
        {
            return new ApiResult<IReadOnlyList<CabinetComponentDto>>(false, null, ex.Message);
        }
    }

    // Blueprint endpoints
    public async Task<ApiResult<BlueprintDto>> GenerateBlueprintAsync(Guid kitchenId, GenerateBlueprintRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            using var httpRequest = await CreateAuthorizedRequestAsync(HttpMethod.Post, $"/api/v1/kitchens/{kitchenId}/blueprint/generate");
            httpRequest.Content = JsonContent.Create(request);
            using HttpResponseMessage response = await httpClient.SendAsync(httpRequest, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<BlueprintDto>(false, null, await ExtractErrorAsync(response));
            }

            ServiceResultWrapper<BlueprintDto>? wrapper =
                await response.Content.ReadFromJsonAsync<ServiceResultWrapper<BlueprintDto>>(JsonOptions, cancellationToken);
            if (wrapper is null || !wrapper.Succeeded)
            {
                return new ApiResult<BlueprintDto>(false, null, FormatWrapperError(wrapper));
            }

            return new ApiResult<BlueprintDto>(true, wrapper.Value);
        }
        catch (Exception ex)
        {
            return new ApiResult<BlueprintDto>(false, null, ex.Message);
        }
    }

    public async Task<ApiResult<string>> GetBlueprintSvgAsync(Guid kitchenId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, $"/api/v1/kitchens/{kitchenId}/blueprint/svg");
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<string>(false, null, await ExtractErrorAsync(response));
            }

            ServiceResultWrapper<string>? result =
                await response.Content.ReadFromJsonAsync<ServiceResultWrapper<string>>(JsonOptions, cancellationToken);
            if (result is null || !result.Succeeded)
            {
                return new ApiResult<string>(false, null, FormatWrapperError(result));
            }

            return new ApiResult<string>(true, result.Value);
        }
        catch (Exception ex)
        {
            return new ApiResult<string>(false, null, ex.Message);
        }
    }

    public async Task<ApiResult<string>> GetBlueprintThreeJsAsync(Guid kitchenId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, $"/api/v1/kitchens/{kitchenId}/blueprint/threejs");
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<string>(false, null, await ExtractErrorAsync(response));
            }

            ServiceResultWrapper<string>? result =
                await response.Content.ReadFromJsonAsync<ServiceResultWrapper<string>>(JsonOptions, cancellationToken);
            if (result is null || !result.Succeeded)
            {
                return new ApiResult<string>(false, null, FormatWrapperError(result));
            }

            return new ApiResult<string>(true, result.Value);
        }
        catch (Exception ex)
        {
            return new ApiResult<string>(false, null, ex.Message);
        }
    }

    // Cut List endpoints
    public async Task<ApiResult<CutListDto>> GenerateCutListAsync(Guid kitchenId, GenerateCutListRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            using var httpRequest = await CreateAuthorizedRequestAsync(HttpMethod.Post, $"/api/v1/kitchens/{kitchenId}/cutlist/generate");
            httpRequest.Content = JsonContent.Create(request);
            using HttpResponseMessage response = await httpClient.SendAsync(httpRequest, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<CutListDto>(false, null, await ExtractErrorAsync(response));
            }

            ServiceResultWrapper<CutListDto>? wrapper =
                await response.Content.ReadFromJsonAsync<ServiceResultWrapper<CutListDto>>(JsonOptions, cancellationToken);
            if (wrapper is null || !wrapper.Succeeded)
            {
                return new ApiResult<CutListDto>(false, null, FormatWrapperError(wrapper));
            }

            return new ApiResult<CutListDto>(true, wrapper.Value);
        }
        catch (Exception ex)
        {
            return new ApiResult<CutListDto>(false, null, ex.Message);
        }
    }

    public async Task<ApiResult<ExportResultDto>> ExportCutListAsync(Guid kitchenId, ExportCutListRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            using var httpRequest = await CreateAuthorizedRequestAsync(HttpMethod.Post, $"/api/v1/kitchens/{kitchenId}/cutlist/export");
            httpRequest.Content = JsonContent.Create(request);
            using HttpResponseMessage response = await httpClient.SendAsync(httpRequest, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<ExportResultDto>(false, null, await ExtractErrorAsync(response));
            }

            ServiceResultWrapper<ExportResultDto>? wrapper =
                await response.Content.ReadFromJsonAsync<ServiceResultWrapper<ExportResultDto>>(JsonOptions, cancellationToken);
            if (wrapper is null || !wrapper.Succeeded)
            {
                return new ApiResult<ExportResultDto>(false, null, FormatWrapperError(wrapper));
            }

            return new ApiResult<ExportResultDto>(true, wrapper.Value);
        }
        catch (Exception ex)
        {
            return new ApiResult<ExportResultDto>(false, null, ex.Message);
        }
    }

    public async Task<ApiResult<DCFormaCalc.Application.Preferences.UserPreferencesDto>> UpdatePreferencesAsync(DCFormaCalc.Application.Preferences.UpdatePreferencesRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            using var httpRequest = await CreateAuthorizedRequestAsync(HttpMethod.Put, "/api/v1/preferences");
            httpRequest.Content = JsonContent.Create(request);
            using HttpResponseMessage response = await httpClient.SendAsync(httpRequest, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<DCFormaCalc.Application.Preferences.UserPreferencesDto>(false, null, await ExtractErrorAsync(response));
            }

            DCFormaCalc.Application.Preferences.UserPreferencesDto? prefs = await response.Content.ReadFromJsonAsync<DCFormaCalc.Application.Preferences.UserPreferencesDto>(JsonOptions, cancellationToken);
            return new ApiResult<DCFormaCalc.Application.Preferences.UserPreferencesDto>(true, prefs);
        }
        catch (Exception ex)
        {
            return new ApiResult<DCFormaCalc.Application.Preferences.UserPreferencesDto>(false, null, ex.Message);
        }
    }

    public async Task<ApiResult<DCFormaCalc.Application.Preferences.UserPreferencesDto>> GetPreferencesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, "/api/v1/preferences");
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<DCFormaCalc.Application.Preferences.UserPreferencesDto>(false, null, await ExtractErrorAsync(response));
            }

            DCFormaCalc.Application.Preferences.UserPreferencesDto? prefs = await response.Content.ReadFromJsonAsync<DCFormaCalc.Application.Preferences.UserPreferencesDto>(JsonOptions, cancellationToken);
            return new ApiResult<DCFormaCalc.Application.Preferences.UserPreferencesDto>(true, prefs);
        }
        catch (Exception ex)
        {
            return new ApiResult<DCFormaCalc.Application.Preferences.UserPreferencesDto>(false, null, ex.Message);
        }
    }

    private sealed record ServiceResultWrapper<T>(bool Succeeded, T? Value, string? ErrorCode, IReadOnlyList<string>? Errors);

    private static string FormatWrapperError<T>(ServiceResultWrapper<T>? wrapper)
    {
        if (wrapper?.Errors is { Count: > 0 })
        {
            return string.Join(" ", wrapper.Errors);
        }

        return wrapper?.ErrorCode ?? "Unexpected empty API response.";
    }

    private async Task<ApiResult<AuthResponse>> SendAuthAsync<TBody>(string uri, TBody body, CancellationToken ct)
    {
        try
        {
            using HttpResponseMessage response = await httpClient.PostAsJsonAsync(uri, body, ct);
            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<AuthResponse>(false, null, await ExtractErrorAsync(response));
            }

            AuthResponse? auth = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions, ct);
            if (auth is not null && !string.IsNullOrWhiteSpace(auth.AccessToken))
            {
                await tokenStore.SaveAccessTokenAsync(auth.AccessToken);
            }

            return new ApiResult<AuthResponse>(true, auth);
        }
        catch (Exception ex)
        {
            return new ApiResult<AuthResponse>(false, null, ex.Message);
        }
    }

    private async Task<HttpRequestMessage> CreateAuthorizedRequestAsync(HttpMethod method, string uri)
    {
        var request = new HttpRequestMessage(method, uri);
        string? token = await tokenStore.GetAccessTokenAsync();
        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        return request;
    }

    private static async Task<string> ExtractErrorAsync(HttpResponseMessage response)
    {
        string raw = await response.Content.ReadAsStringAsync();
        if (!string.IsNullOrWhiteSpace(raw))
        {
            try
            {
                using var doc = JsonDocument.Parse(raw);
                if (doc.RootElement.TryGetProperty("detail", out JsonElement detail))
                {
                    return detail.GetString() ?? $"HTTP {(int)response.StatusCode}";
                }
                if (doc.RootElement.TryGetProperty("errors", out JsonElement errors) &&
                    errors.ValueKind == JsonValueKind.Array &&
                    errors.GetArrayLength() > 0)
                {
                    return string.Join(" ", errors.EnumerateArray().Select(e => e.GetString()).Where(s => !string.IsNullOrWhiteSpace(s)));
                }
            }
            catch { }
        }
        return $"HTTP {(int)response.StatusCode} ({response.ReasonPhrase})";
    }

    private sealed record HealthPayload(string? Status, string? Service, string? Version);
}

