namespace Mall.Contracts.Catalog;

public sealed record ProductCatalogPageDto(
    IReadOnlyList<ProductDto> Items,
    IReadOnlyList<string> Categories,
    string SelectedCategory,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);
