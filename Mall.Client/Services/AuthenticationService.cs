using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Mall.Contracts.Auth;

namespace Mall.Client.Services;

public sealed class AuthenticationService(
    HttpClient httpClient,
    BrowserStorageService storage,
    JwtAuthenticationStateProvider authStateProvider)
{
    private const string StorageKey = "mall.auth.session";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public event Action? Changed;
    public event Action? SignInRequested;

    public UserSummaryDto? CurrentUser { get; private set; }
    public string? Token { get; private set; }
    public bool IsAuthenticated => CurrentUser is not null && !string.IsNullOrWhiteSpace(Token);

    public async Task InitializeAsync()
    {
        var json = await storage.GetItemAsync(StorageKey);
        if (string.IsNullOrWhiteSpace(json))
        {
            ClearSession();
            return;
        }

        var session = JsonSerializer.Deserialize<AuthResponse>(json, JsonOptions);
        if (session is null || session.ExpiresAtUtc <= DateTime.UtcNow)
        {
            await LogoutAsync();
            return;
        }

        ApplySession(session, persist: false);
    }

    public async Task<(bool Success, string? Error)> LoginAsync(LoginRequest request)
    {
        var response = await httpClient.PostAsJsonAsync("api/auth/login", request);
        if (!response.IsSuccessStatusCode)
        {
            return (false, await ReadErrorAsync(response));
        }

        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        if (auth is null)
        {
            return (false, "µ«¬ºœÏ”¶Ω‚Œˆ ß∞‹°£");
        }

        await ApplyAndPersistAsync(auth);
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> RegisterAsync(RegisterRequest request)
    {
        var response = await httpClient.PostAsJsonAsync("api/auth/register", request);
        if (!response.IsSuccessStatusCode)
        {
            return (false, await ReadErrorAsync(response));
        }

        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        if (auth is null)
        {
            return (false, "◊¢≤·œÏ”¶Ω‚Œˆ ß∞‹°£");
        }

        await ApplyAndPersistAsync(auth);
        return (true, null);
    }

    public async Task LogoutAsync()
    {
        await storage.RemoveItemAsync(StorageKey);
        ClearSession();
        Changed?.Invoke();
    }

    public void RequestSignIn() => SignInRequested?.Invoke();

    private async Task ApplyAndPersistAsync(AuthResponse auth)
    {
        ApplySession(auth, persist: true);
        await storage.SetItemAsync(StorageKey, JsonSerializer.Serialize(auth, JsonOptions));
    }

    private void ApplySession(AuthResponse auth, bool persist)
    {
        CurrentUser = auth.User;
        Token = auth.Token;
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        authStateProvider.SetAuthenticated(auth.User);
        Changed?.Invoke();
    }

    private void ClearSession()
    {
        CurrentUser = null;
        Token = null;
        httpClient.DefaultRequestHeaders.Authorization = null;
        authStateProvider.SetAnonymous();
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        try
        {
            var payload = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);
            if (!string.IsNullOrWhiteSpace(payload?.Message))
            {
                return payload.Message;
            }
        }
        catch
        {
        }

        return "«Î«Û ß∞‹£¨«Î…‘∫Û÷ÿ ‘°£";
    }

    private sealed record ApiErrorResponse(string? Message);
}
