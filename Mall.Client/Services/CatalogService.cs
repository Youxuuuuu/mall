using System.Net.Http.Json;
using Mall.Contracts.Catalog;

namespace Mall.Client.Services;

public sealed class CatalogService(HttpClient httpClient)
{
    private const string AllCategory = "全部商品";

    public async Task<ProductCatalogPageDto> GetProductsAsync(
        string? category = null,
        int page = 1,
        string? keyword = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        CancellationToken cancellationToken = default)
    {
        var query = BuildQuery(category, page, keyword, minPrice, maxPrice);
        var endpoint = $"api/products?{string.Join("&", query)}";
        return await httpClient.GetFromJsonAsync<ProductCatalogPageDto>(endpoint, cancellationToken)
            ?? CreateEmptyCatalog();
    }

    private static List<string> BuildQuery(string? category, int page, string? keyword, decimal? minPrice, decimal? maxPrice)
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

        return query;
    }

    private static ProductCatalogPageDto CreateEmptyCatalog()
        => new([], [AllCategory], AllCategory, 1, 8, 0, 0);
}