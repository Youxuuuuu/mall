using System.Net.Http.Json;
using System.Text.Json;
using Mall.Contracts.Cart;

namespace Mall.Client.Services;

public sealed class CartApiService(HttpClient httpClient, AuthenticationService authenticationService)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public event Action? Changed;
    public CartDto? CurrentCart { get; private set; }

    public async Task InitializeAsync()
    {
        authenticationService.Changed += HandleAuthenticationChanged;
        if (authenticationService.IsAuthenticated)
        {
            await RefreshAsync();
        }
    }

    public async Task<string?> RefreshAsync()
    {
        if (!authenticationService.IsAuthenticated)
        {
            CurrentCart = null;
            Changed?.Invoke();
            return null;
        }

        var response = await httpClient.GetAsync("api/cart");
        if (!response.IsSuccessStatusCode)
        {
            return await ReadErrorAsync(response);
        }

        CurrentCart = await response.Content.ReadFromJsonAsync<CartDto>(JsonOptions);
        Changed?.Invoke();
        return null;
    }

    public Task<string?> AddItemAsync(Guid productId, int quantity = 1)
        => SendAsync(() => httpClient.PostAsJsonAsync("api/cart/items", new AddCartItemRequest { ProductId = productId, Quantity = quantity }));

    public Task<string?> UpdateQuantityAsync(Guid productId, int quantity)
        => SendAsync(() => httpClient.PatchAsJsonAsync($"api/cart/items/{productId}", new UpdateCartItemQuantityRequest { Quantity = quantity }));

    public Task<string?> RemoveItemAsync(Guid productId)
        => SendAsync(() => httpClient.DeleteAsync($"api/cart/items/{productId}"));

    private async Task<string?> SendAsync(Func<Task<HttpResponseMessage>> sender)
    {
        if (!authenticationService.IsAuthenticated)
        {
            authenticationService.RequestSignIn();
            return "请先登录后再操作购物车。";
        }

        var response = await sender();
        if (!response.IsSuccessStatusCode)
        {
            return await ReadErrorAsync(response);
        }

        CurrentCart = await response.Content.ReadFromJsonAsync<CartDto>(JsonOptions);
        Changed?.Invoke();
        return null;
    }

    private void HandleAuthenticationChanged()
    {
        if (!authenticationService.IsAuthenticated)
        {
            CurrentCart = null;
            Changed?.Invoke();
        }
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

        return "购物车请求失败，请稍后重试。";
    }

    private sealed record ApiErrorResponse(string? Message);
}
