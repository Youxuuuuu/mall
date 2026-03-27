using System.Net.Http.Json;
using Mall.Contracts.Catalog;

namespace Mall.Client.Services;

public sealed class CatalogService(HttpClient httpClient)
{
    public async Task<IReadOnlyList<ProductDto>> GetProductsAsync(CancellationToken cancellationToken = default)
    {
        return await httpClient.GetFromJsonAsync<IReadOnlyList<ProductDto>>("api/products", cancellationToken)
            ?? Array.Empty<ProductDto>();
    }
}
