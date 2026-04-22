using Mall.Api.Data;
using Mall.Api.Entities;
using Mall.Api.Infrastructure.Errors;
using Microsoft.EntityFrameworkCore;

namespace Mall.Api.Services;

public sealed class FavoriteService(MallDbContext dbContext) : IFavoriteService
{
    public async Task AddAsync(string userId, Guid productId, CancellationToken cancellationToken = default)
    {
        var productExists = await dbContext.Products.AnyAsync(x => x.Id == productId, cancellationToken);
        if (!productExists)
        {
            throw new ApiException("商品不存在。", StatusCodes.Status404NotFound);
        }

        var exists = await dbContext.Favorites.AnyAsync(x => x.UserId == userId && x.ProductId == productId, cancellationToken);
        if (exists)
        {
            return;
        }

        dbContext.Favorites.Add(new Favorite
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ProductId = productId,
            CreatedAtUtc = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(string userId, Guid productId, CancellationToken cancellationToken = default)
    {
        var favorite = await dbContext.Favorites.FirstOrDefaultAsync(x => x.UserId == userId && x.ProductId == productId, cancellationToken);
        if (favorite is null)
        {
            return;
        }

        dbContext.Favorites.Remove(favorite);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}