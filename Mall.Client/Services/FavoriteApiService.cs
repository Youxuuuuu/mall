using System.Net.Http.Json;
using System.Text.Json;
using Mall.Contracts.Catalog;

namespace Mall.Client.Services;

public sealed class FavoriteApiService(HttpClient httpClient, AuthenticationService authenticationService)
{
    private const string AllCategory = "全部商品";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<ProductCatalogPageDto> GetFavoritesAsync(
        string? category = null,
        int page = 1,
        string? keyword = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string> { $"page={Math.Max(page, 1)}" };

        if (!string.IsNullOrWhiteSpace(category) && !string.Equals(category, AllCategory, StringComparison.Ordinal))
        {
            query.Add($"category={Uri.EscapeDataString(category)}");
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query.Add($"keyword={Uri.EscapeDataString(keyword.Trim())}");
        }

        if (minPrice is not null)
        {
            query.Add($"minPrice={minPrice.Value}");
        }

        if (maxPrice is not null)
        {
            query.Add($"maxPrice={maxPrice.Value}");
        }

        var endpoint = $"api/favorites?{string.Join("&", query)}";
        return await httpClient.GetFromJsonAsync<ProductCatalogPageDto>(endpoint, cancellationToken)
            ?? CreateEmptyCatalog();
    }

    public Task<string?> SetFavoriteAsync(Guid productId, bool isFavorite)
        => isFavorite ? AddAsync(productId) : RemoveAsync(productId);

    public Task<string?> AddAsync(Guid productId)
        => SendAsync(() => httpClient.PostAsync($"api/favorites/{productId}", content: null), "收藏商品前请先登录。");

    public Task<string?> RemoveAsync(Guid productId)
        => SendAsync(() => httpClient.DeleteAsync($"api/favorites/{productId}"), "取消收藏前请先登录。");

    private async Task<string?> SendAsync(Func<Task<HttpResponseMessage>> sender, string signInMessage)
    {
        if (!authenticationService.IsAuthenticated)
        {
            authenticationService.RequestSignIn();
            return signInMessage;
        }

        var response = await sender();
        if (!response.IsSuccessStatusCode)
        {
            return await ReadErrorAsync(response);
        }

        return null;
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

        return "收藏请求失败，请稍后重试。";
    }

    private static ProductCatalogPageDto CreateEmptyCatalog()
        => new([], [AllCategory], AllCategory, 1, 8, 0, 0);

    private sealed record ApiErrorResponse(string? Message);
}