namespace Mall.Contracts.Catalog;

public sealed record ProductDto(
    Guid Id,
    string Name,
    string Category,
    string Description,
    decimal Price,
    int Stock,
    string ImageUrl,
    bool IsFeatured,
    bool IsFavorite);