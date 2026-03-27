using Mall.Api.Data;
using Mall.Api.Entities;
using Mall.Api.Infrastructure.Errors;
using Mall.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Mall.Tests;

public sealed class CartServiceTests
{
    [Fact]
    public async Task AddItemAsync_MergesQuantity_ForSameProduct()
    {
        await using var dbContext = CreateContext(nameof(AddItemAsync_MergesQuantity_ForSameProduct));
        SeedProducts(dbContext);
        var service = new CartService(dbContext);
        var productId = KnownProductId;

        await service.AddItemAsync("user-1", productId, 1);
        var cart = await service.AddItemAsync("user-1", productId, 2);

        var item = Assert.Single(cart.Items);
        Assert.Equal(3, item.Quantity);
        Assert.Equal(3, cart.TotalQuantity);
    }

    [Fact]
    public async Task UpdateQuantityAsync_RemovesItem_WhenQuantityIsZero()
    {
        await using var dbContext = CreateContext(nameof(UpdateQuantityAsync_RemovesItem_WhenQuantityIsZero));
        SeedProducts(dbContext);
        var service = new CartService(dbContext);

        await service.AddItemAsync("user-1", KnownProductId, 2);
        var cart = await service.UpdateQuantityAsync("user-1", KnownProductId, 0);

        Assert.Empty(cart.Items);
        Assert.Equal(0, cart.TotalQuantity);
        Assert.Equal(0m, cart.TotalAmount);
    }

    [Fact]
    public async Task AddItemAsync_Throws_WhenProductDoesNotExist()
    {
        await using var dbContext = CreateContext(nameof(AddItemAsync_Throws_WhenProductDoesNotExist));
        SeedProducts(dbContext);
        var service = new CartService(dbContext);

        var exception = await Assert.ThrowsAsync<ApiException>(() => service.AddItemAsync("user-1", Guid.NewGuid(), 1));

        Assert.Equal(StatusCodes.Status404NotFound, exception.StatusCode);
    }

    [Fact]
    public async Task AddItemAsync_Throws_WhenStockUnavailable()
    {
        await using var dbContext = CreateContext(nameof(AddItemAsync_Throws_WhenStockUnavailable));
        SeedProducts(dbContext, stock: 0);
        var service = new CartService(dbContext);

        var exception = await Assert.ThrowsAsync<ApiException>(() => service.AddItemAsync("user-1", KnownProductId, 1));

        Assert.Equal(StatusCodes.Status400BadRequest, exception.StatusCode);
    }

    private static readonly Guid KnownProductId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    private static MallDbContext CreateContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<MallDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new MallDbContext(options);
    }

    private static void SeedProducts(MallDbContext dbContext, int stock = 8)
    {
        dbContext.Products.Add(new Product
        {
            Id = KnownProductId,
            Name = "Test Product",
            Category = "Test",
            Description = "Fixture",
            Price = 88m,
            Stock = stock,
            ImageUrl = "/images/test.svg",
            IsFeatured = false
        });
        dbContext.SaveChanges();
    }
}
