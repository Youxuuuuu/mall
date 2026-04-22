namespace Mall.Api.Services;

public interface IFavoriteService
{
    Task AddAsync(string userId, Guid productId, CancellationToken cancellationToken = default);
    Task RemoveAsync(string userId, Guid productId, CancellationToken cancellationToken = default);
}