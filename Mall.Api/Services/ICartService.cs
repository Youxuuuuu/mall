using Mall.Contracts.Cart;

namespace Mall.Api.Services;

public interface ICartService
{
    Task<CartDto> GetCartAsync(string userId, CancellationToken cancellationToken = default);
    Task<CartDto> AddItemAsync(string userId, Guid productId, int quantity, CancellationToken cancellationToken = default);
    Task<CartDto> UpdateQuantityAsync(string userId, Guid productId, int quantity, CancellationToken cancellationToken = default);
    Task<CartDto> RemoveItemAsync(string userId, Guid productId, CancellationToken cancellationToken = default);
}
