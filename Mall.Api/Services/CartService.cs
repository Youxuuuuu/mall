using Mall.Api.Data;
using Mall.Api.Entities;
using Mall.Api.Infrastructure.Errors;
using Mall.Contracts.Cart;
using Microsoft.EntityFrameworkCore;

namespace Mall.Api.Services;

public sealed class CartService(MallDbContext dbContext) : ICartService
{
    public async Task<CartDto> GetCartAsync(string userId, CancellationToken cancellationToken = default)
    {
        var cart = await GetOrCreateCartEntityAsync(userId, cancellationToken);
        return MapCart(cart);
    }

    public async Task<CartDto> AddItemAsync(string userId, Guid productId, int quantity, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
        {
            throw new ApiException("商品数量必须大于 0。", StatusCodes.Status400BadRequest);
        }

        var cart = await GetOrCreateCartEntityAsync(userId, cancellationToken);
        var product = await dbContext.Products.FirstOrDefaultAsync(x => x.Id == productId, cancellationToken)
            ?? throw new ApiException("商品不存在。", StatusCodes.Status404NotFound);

        if (product.Stock <= 0)
        {
            throw new ApiException("该商品暂时缺货。", StatusCodes.Status400BadRequest);
        }

        var existingItem = cart.Items.FirstOrDefault(x => x.ProductId == productId);
        if (existingItem is null)
        {
            if (quantity > product.Stock)
            {
                throw new ApiException("加入数量超过库存。", StatusCodes.Status400BadRequest);
            }

            dbContext.CartItems.Add(new CartItem
            {
                Id = Guid.NewGuid(),
                CartId = cart.Id,
                ProductId = productId,
                Quantity = quantity
            });
        }
        else
        {
            var targetQuantity = existingItem.Quantity + quantity;
            if (targetQuantity > product.Stock)
            {
                throw new ApiException("加入数量超过库存。", StatusCodes.Status400BadRequest);
            }

            existingItem.Quantity = targetQuantity;
        }

        cart.UpdatedAtUtc = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return await ReloadCartAsync(cart.Id, cancellationToken);
    }

    public async Task<CartDto> UpdateQuantityAsync(string userId, Guid productId, int quantity, CancellationToken cancellationToken = default)
    {
        var cart = await GetOrCreateCartEntityAsync(userId, cancellationToken);
        var item = cart.Items.FirstOrDefault(x => x.ProductId == productId)
            ?? throw new ApiException("购物车中没有该商品。", StatusCodes.Status404NotFound);

        if (quantity <= 0)
        {
            dbContext.CartItems.Remove(item);
        }
        else
        {
            var product = await dbContext.Products.FirstOrDefaultAsync(x => x.Id == productId, cancellationToken)
                ?? throw new ApiException("商品不存在。", StatusCodes.Status404NotFound);

            if (quantity > product.Stock)
            {
                throw new ApiException("修改后的数量超过库存。", StatusCodes.Status400BadRequest);
            }

            item.Quantity = quantity;
        }

        cart.UpdatedAtUtc = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return await ReloadCartAsync(cart.Id, cancellationToken);
    }

    public async Task<CartDto> RemoveItemAsync(string userId, Guid productId, CancellationToken cancellationToken = default)
    {
        var cart = await GetOrCreateCartEntityAsync(userId, cancellationToken);
        var item = cart.Items.FirstOrDefault(x => x.ProductId == productId);
        if (item is null)
        {
            return MapCart(cart);
        }

        dbContext.CartItems.Remove(item);
        cart.UpdatedAtUtc = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return await ReloadCartAsync(cart.Id, cancellationToken);
    }

    private async Task<Cart> GetOrCreateCartEntityAsync(string userId, CancellationToken cancellationToken)
    {
        var cart = await dbContext.Carts
            .Include(x => x.Items)
            .ThenInclude(x => x.Product)
            .FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

        if (cart is not null)
        {
            return cart;
        }

        cart = new Cart
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };

        dbContext.Carts.Add(cart);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await dbContext.Carts
            .Include(x => x.Items)
            .ThenInclude(x => x.Product)
            .FirstAsync(x => x.Id == cart.Id, cancellationToken);
    }

    private async Task<CartDto> ReloadCartAsync(Guid cartId, CancellationToken cancellationToken)
    {
        var cart = await dbContext.Carts
            .Include(x => x.Items)
            .ThenInclude(x => x.Product)
            .FirstAsync(x => x.Id == cartId, cancellationToken);

        return MapCart(cart);
    }

    private static CartDto MapCart(Cart cart)
    {
        var items = cart.Items
            .Where(x => x.Product is not null)
            .Select(x => new CartItemDto(
                x.ProductId,
                x.Product!.Name,
                x.Product.Category,
                x.Product.ImageUrl,
                x.Product.Price,
                x.Quantity,
                x.Product.Stock,
                x.Product.Price * x.Quantity))
            .OrderBy(x => x.Category)
            .ThenBy(x => x.ProductName)
            .ToArray();

        return new CartDto(
            cart.Id,
            cart.UserId,
            items,
            items.Sum(x => x.Quantity),
            items.Sum(x => x.LineTotal),
            cart.UpdatedAtUtc);
    }
}
