using Mall.Api.Data;
using Mall.Api.Entities;
using Mall.Api.Infrastructure.Errors;
using Mall.Contracts.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Mall.Api.Services;

public sealed class CatalogQueryService(MallDbContext dbContext) : ICatalogQueryService
{
    private const int PageSize = 8;
    private const string AllCategory = "全部商品";

    private static readonly string[] OrderedCategories =
    [
        "绘本阅读",
        "启蒙玩具",
        "洗护护理",
        "学习出行",
        "喂养用品",
        "睡眠陪伴"
    ];

    public Task<ProductCatalogPageDto> GetProductsAsync(
        string? userId,
        string? category,
        string? keyword,
        decimal? minPrice,
        decimal? maxPrice,
        int page,
        CancellationToken cancellationToken = default)
    {
        return BuildCatalogAsync(
            dbContext.Products.AsNoTracking(),
            userId,
            category,
            keyword,
            minPrice,
            maxPrice,
            page,
            cancellationToken);
    }

    public Task<ProductCatalogPageDto> GetFavoritesAsync(
        string userId,
        string? category,
        string? keyword,
        decimal? minPrice,
        decimal? maxPrice,
        int page,
        CancellationToken cancellationToken = default)
    {
        var favoriteProductIds = dbContext.Favorites
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(x => x.ProductId);

        var query = dbContext.Products
            .AsNoTracking()
            .Where(product => favoriteProductIds.Contains(product.Id));

        return BuildCatalogAsync(query, userId, category, keyword, minPrice, maxPrice, page, cancellationToken, isFavoriteCatalog: true);
    }

    private async Task<ProductCatalogPageDto> BuildCatalogAsync(
        IQueryable<Product> query,
        string? userId,
        string? category,
        string? keyword,
        decimal? minPrice,
        decimal? maxPrice,
        int page,
        CancellationToken cancellationToken,
        bool isFavoriteCatalog = false)
    {
        ValidatePriceRange(minPrice, maxPrice);

        var selectedCategory = NormalizeCategory(category);
        var categories = BuildCategories();
        var currentPage = Math.Max(page, 1);

        if (!IsAllCategory(selectedCategory) && !OrderedCategories.Contains(selectedCategory, StringComparer.Ordinal))
        {
            return new ProductCatalogPageDto([], categories, selectedCategory, 1, PageSize, 0, 0);
        }

        query = ApplyFilters(query, selectedCategory, keyword, minPrice, maxPrice);

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)PageSize);
        currentPage = totalPages == 0 ? 1 : Math.Min(currentPage, totalPages);

        var products = await query
            .OrderByDescending(product => product.IsFeatured)
            .ThenBy(product => Array.IndexOf(OrderedCategories, product.Category))
            .ThenBy(product => product.Name)
            .Skip((currentPage - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);

        HashSet<Guid> favoriteProductIds;
        if (isFavoriteCatalog)
        {
            favoriteProductIds = products.Select(x => x.Id).ToHashSet();
        }
        else if (string.IsNullOrWhiteSpace(userId))
        {
            favoriteProductIds = [];
        }
        else
        {
            favoriteProductIds = await dbContext.Favorites
                .AsNoTracking()
                .Where(x => x.UserId == userId)
                .Select(x => x.ProductId)
                .ToHashSetAsync(cancellationToken);
        }

        var items = products
            .Select(product => new ProductDto(
                product.Id,
                product.Name,
                product.Category,
                product.Description,
                product.Price,
                product.Stock,
                product.ImageUrl,
                product.IsFeatured,
                favoriteProductIds.Contains(product.Id)))
            .ToList();

        return new ProductCatalogPageDto(items, categories, selectedCategory, currentPage, PageSize, totalCount, totalPages);
    }

    private static IQueryable<Product> ApplyFilters(
        IQueryable<Product> query,
        string selectedCategory,
        string? keyword,
        decimal? minPrice,
        decimal? maxPrice)
    {
        if (!IsAllCategory(selectedCategory))
        {
            query = query.Where(product => product.Category == selectedCategory);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var trimmedKeyword = keyword.Trim();
            query = query.Where(product =>
                product.Name.Contains(trimmedKeyword) ||
                product.Category.Contains(trimmedKeyword) ||
                product.Description.Contains(trimmedKeyword));
        }

        if (minPrice is not null)
        {
            query = query.Where(product => product.Price >= minPrice.Value);
        }

        if (maxPrice is not null)
        {
            query = query.Where(product => product.Price <= maxPrice.Value);
        }

        return query;
    }

    private static void ValidatePriceRange(decimal? minPrice, decimal? maxPrice)
    {
        if (minPrice is < 0 || maxPrice is < 0)
        {
            throw new ApiException("价格不能小于 0。", StatusCodes.Status400BadRequest);
        }

        if (minPrice is not null && maxPrice is not null && minPrice > maxPrice)
        {
            throw new ApiException("最低价不能高于最高价。", StatusCodes.Status400BadRequest);
        }
    }

    private static string NormalizeCategory(string? category)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            return AllCategory;
        }

        var trimmed = category.Trim();
        return IsAllCategory(trimmed) ? AllCategory : trimmed;
    }

    private static bool IsAllCategory(string category)
    {
        return string.Equals(category, AllCategory, StringComparison.Ordinal);
    }

    private static IReadOnlyList<string> BuildCategories()
    {
        return [AllCategory, .. OrderedCategories];
    }
}