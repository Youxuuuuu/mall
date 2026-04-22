using Mall.Contracts.Catalog;

namespace Mall.Api.Services;

public interface ICatalogQueryService
{
    Task<ProductCatalogPageDto> GetProductsAsync(
        string? userId,
        string? category,
        string? keyword,
        decimal? minPrice,
        decimal? maxPrice,
        int page,
        CancellationToken cancellationToken = default);

    Task<ProductCatalogPageDto> GetFavoritesAsync(
        string userId,
        string? category,
        string? keyword,
        decimal? minPrice,
        decimal? maxPrice,
        int page,
        CancellationToken cancellationToken = default);
}