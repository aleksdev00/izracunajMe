namespace DCFormaCalc.Mobile.Services.Auth;

/// <summary>
/// Abstraction over secure on-device token persistence (MAUI SecureStorage).
/// </summary>
public interface IAuthTokenStore
{
    Task<string?> GetAccessTokenAsync();

    Task SaveAccessTokenAsync(string token);

    void ClearAccessToken();
}

public sealed class SecureAuthTokenStore : IAuthTokenStore
{
    private const string AccessTokenKey = "dcformacalc_access_token";

    public async Task<string?> GetAccessTokenAsync()
    {
        try
        {
            return await SecureStorage.Default.GetAsync(AccessTokenKey);
        }
        catch
        {
            return null;
        }
    }

    public Task SaveAccessTokenAsync(string token) =>
        SecureStorage.Default.SetAsync(AccessTokenKey, token);

    public void ClearAccessToken() =>
        SecureStorage.Default.Remove(AccessTokenKey);
}
