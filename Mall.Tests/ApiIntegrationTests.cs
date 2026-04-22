using System.Net.Http.Headers;
using System.Net.Http.Json;
using Mall.Api.Data;
using Mall.Contracts.Auth;
using Mall.Contracts.Cart;
using Mall.Contracts.Catalog;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace Mall.Tests;

public sealed class ApiIntegrationTests : IClassFixture<MallApiFactory>
{
    private readonly MallApiFactory _factory;

    public ApiIntegrationTests(MallApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Register_Login_And_Access_Protected_Cart_Endpoint()
    {
        using var client = _factory.CreateClient();
        var registerRequest = new RegisterRequest
        {
            UserName = "user" + Guid.NewGuid().ToString("N")[..6],
            Email = $"user-{Guid.NewGuid():N}@test.local",
            Password = "MallDemo123"
        };

        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", registerRequest);
        registerResponse.EnsureSuccessStatusCode();

        var auth = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);
        var cartResponse = await client.GetAsync("/api/cart");
        cartResponse.EnsureSuccessStatusCode();

        var cart = await cartResponse.Content.ReadFromJsonAsync<CartDto>();
        Assert.NotNull(cart);
        Assert.Empty(cart!.Items);

        client.DefaultRequestHeaders.Authorization = null;
        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = registerRequest.Email, Password = registerRequest.Password });
        loginResponse.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Different_Users_Have_Isolated_Carts()
    {
        using var client1 = _factory.CreateClient();
        using var client2 = _factory.CreateClient();

        var catalog = await client1.GetFromJsonAsync<ProductCatalogPageDto>("/api/products");
        Assert.NotNull(catalog);
        var product = catalog!.Items.First();

        var auth1 = await RegisterAndLoginAsync(client1, "alpha");
        var auth2 = await RegisterAndLoginAsync(client2, "beta");

        client1.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth1.Token);
        client2.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth2.Token);

        var add1 = await client1.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest { ProductId = product.Id, Quantity = 1 });
        add1.EnsureSuccessStatusCode();

        var add2 = await client2.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest { ProductId = product.Id, Quantity = 3 });
        add2.EnsureSuccessStatusCode();

        var cart1 = await client1.GetFromJsonAsync<CartDto>("/api/cart");
        var cart2 = await client2.GetFromJsonAsync<CartDto>("/api/cart");

        Assert.NotNull(cart1);
        Assert.NotNull(cart2);
        Assert.Equal(1, Assert.Single(cart1!.Items).Quantity);
        Assert.Equal(3, Assert.Single(cart2!.Items).Quantity);
    }

    [Fact]
    public async Task Products_Endpoint_Returns_Paginated_Seeded_Data()
    {
        using var client = _factory.CreateClient();

        var catalog = await client.GetFromJsonAsync<ProductCatalogPageDto>("/api/products?page=1");

        Assert.NotNull(catalog);
        Assert.Equal(8, catalog!.Items.Count);
        Assert.Equal(24, catalog.TotalCount);
        Assert.Equal(3, catalog.TotalPages);
        Assert.Equal("全部商品", catalog.SelectedCategory);
        Assert.Contains("绘本阅读", catalog.Categories);
        Assert.DoesNotContain(catalog.Items, product => product.Name.Contains("键盘"));
        Assert.All(catalog.Items, product => Assert.False(product.IsFavorite));
    }

    [Fact]
    public async Task Products_Endpoint_Filters_By_Category()
    {
        using var client = _factory.CreateClient();

        var catalog = await client.GetFromJsonAsync<ProductCatalogPageDto>("/api/products?category=%E7%BB%98%E6%9C%AC%E9%98%85%E8%AF%BB&page=1");

        Assert.NotNull(catalog);
        Assert.Equal("绘本阅读", catalog!.SelectedCategory);
        Assert.Equal(4, catalog.TotalCount);
        Assert.Equal(1, catalog.TotalPages);
        Assert.All(catalog.Items, product => Assert.Equal("绘本阅读", product.Category));
    }

    [Fact]
    public async Task Products_Endpoint_Applies_Keyword_And_Price_Filters()
    {
        using var client = _factory.CreateClient();

        var catalog = await client.GetFromJsonAsync<ProductCatalogPageDto>("/api/products?keyword=%E4%B9%A6%E5%8C%85&minPrice=200&maxPrice=400&page=1");

        Assert.NotNull(catalog);
        Assert.Equal(1, catalog!.TotalCount);
        var item = Assert.Single(catalog.Items);
        Assert.Contains("书包", item.Name);
        Assert.InRange(item.Price, 200m, 400m);
    }

    [Fact]
    public async Task Products_Endpoint_Returns_Favorite_State_For_Authenticated_User()
    {
        using var client = _factory.CreateClient();
        var auth = await RegisterAndLoginAsync(client, "favorite-state");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

        var initialCatalog = await client.GetFromJsonAsync<ProductCatalogPageDto>("/api/products?page=1");
        Assert.NotNull(initialCatalog);
        var favoriteProduct = initialCatalog!.Items.First();

        var addFavoriteResponse = await client.PostAsync($"/api/favorites/{favoriteProduct.Id}", null);
        addFavoriteResponse.EnsureSuccessStatusCode();

        var updatedCatalog = await client.GetFromJsonAsync<ProductCatalogPageDto>("/api/products?page=1");
        Assert.NotNull(updatedCatalog);
        Assert.True(updatedCatalog!.Items.Single(product => product.Id == favoriteProduct.Id).IsFavorite);
    }

    [Fact]
    public async Task Favorites_Endpoint_Requires_Authentication()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/favorites");

        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Favorites_Endpoint_Returns_Only_Current_User_Favorites()
    {
        using var client1 = _factory.CreateClient();
        using var client2 = _factory.CreateClient();

        var initialCatalog = await client1.GetFromJsonAsync<ProductCatalogPageDto>("/api/products?page=1");
        Assert.NotNull(initialCatalog);
        var firstProduct = initialCatalog!.Items[0];
        var secondProduct = initialCatalog.Items[1];

        var auth1 = await RegisterAndLoginAsync(client1, "fav-alpha");
        var auth2 = await RegisterAndLoginAsync(client2, "fav-beta");

        client1.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth1.Token);
        client2.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth2.Token);

        var add1 = await client1.PostAsync($"/api/favorites/{firstProduct.Id}", null);
        add1.EnsureSuccessStatusCode();

        var add2 = await client2.PostAsync($"/api/favorites/{secondProduct.Id}", null);
        add2.EnsureSuccessStatusCode();

        var favorites = await client1.GetFromJsonAsync<ProductCatalogPageDto>("/api/favorites");

        Assert.NotNull(favorites);
        var favorite = Assert.Single(favorites!.Items);
        Assert.Equal(firstProduct.Id, favorite.Id);
        Assert.True(favorite.IsFavorite);
    }

    [Fact]
    public async Task Products_Endpoint_Returns_Empty_For_Unknown_Category()
    {
        using var client = _factory.CreateClient();

        var catalog = await client.GetFromJsonAsync<ProductCatalogPageDto>("/api/products?category=%E6%9C%AA%E7%9F%A5%E5%88%86%E7%B1%BB&page=1");

        Assert.NotNull(catalog);
        Assert.Equal("未知分类", catalog!.SelectedCategory);
        Assert.Empty(catalog.Items);
        Assert.Equal(0, catalog.TotalCount);
        Assert.Equal(0, catalog.TotalPages);
    }

    [Fact]
    public async Task SeedData_Replaces_Legacy_Office_Catalog_In_Development()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<MallDbContext>(options => options.UseInMemoryDatabase(databaseName));
        services.AddIdentityCore<Mall.Api.Entities.AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddEntityFrameworkStores<MallDbContext>();
        services.AddSingleton<IHostEnvironment>(new TestHostEnvironment("Development"));

        await using var provider = services.BuildServiceProvider();

        await using (var scope = provider.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<MallDbContext>();
            dbContext.Products.Add(new Mall.Api.Entities.Product
            {
                Id = Guid.Parse("82d56468-9321-4638-b8e9-a6d70d2def11"),
                Name = "AeroDesk Pro 键盘",
                Category = "键盘",
                Description = "适合办公与夜间创作。",
                Price = 599m,
                Stock = 8,
                ImageUrl = "/images/keyboard.svg",
                IsFeatured = true
            });
            dbContext.Carts.Add(new Mall.Api.Entities.Cart
            {
                Id = Guid.NewGuid(),
                UserId = "legacy-user",
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            });
            await dbContext.SaveChangesAsync();
        }

        await SeedData.InitializeAsync(provider);

        await using var assertionScope = provider.CreateAsyncScope();
        var assertionDb = assertionScope.ServiceProvider.GetRequiredService<MallDbContext>();
        var productsAfterSeed = await assertionDb.Products.ToListAsync();
        Assert.Equal(24, productsAfterSeed.Count);
        Assert.Contains(productsAfterSeed, product => product.Name.Contains("绘本"));
        Assert.DoesNotContain(productsAfterSeed, product => product.Name.Contains("键盘"));
        Assert.Empty(await assertionDb.Carts.ToListAsync());
    }

    [Fact]
    public async Task SeedData_Keeps_Current_Carts_When_Catalog_Is_Already_Current()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<MallDbContext>(options => options.UseInMemoryDatabase(databaseName));
        services.AddIdentityCore<Mall.Api.Entities.AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddEntityFrameworkStores<MallDbContext>();
        services.AddSingleton<IHostEnvironment>(new TestHostEnvironment("Development"));

        await using var provider = services.BuildServiceProvider();

        var cartId = Guid.NewGuid();
        var productId = Guid.Parse("d4eb03c4-4d05-4e7a-80ab-6341121a4410");

        await using (var scope = provider.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<MallDbContext>();
            dbContext.Products.Add(new Mall.Api.Entities.Product
            {
                Id = productId,
                Name = "1-6年级大容量补习袋",
                Category = "学习出行",
                Description = "适合装绘本、作业本和练习册，周末补课和兴趣班通勤更方便。",
                Price = 88m,
                Stock = 39,
                ImageUrl = "/images/products/kids-study-tote-bag.png",
                IsFeatured = false
            });
            dbContext.Carts.Add(new Mall.Api.Entities.Cart
            {
                Id = cartId,
                UserId = "current-user",
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow,
                Items =
                [
                    new Mall.Api.Entities.CartItem
                    {
                        Id = Guid.NewGuid(),
                        ProductId = productId,
                        Quantity = 2
                    }
                ]
            });
            await dbContext.SaveChangesAsync();
        }

        await SeedData.InitializeAsync(provider);

        await using var assertionScope = provider.CreateAsyncScope();
        var assertionDb = assertionScope.ServiceProvider.GetRequiredService<MallDbContext>();
        var cart = await assertionDb.Carts.Include(x => x.Items).SingleAsync();
        Assert.Equal("current-user", cart.UserId);
        Assert.Single(cart.Items);
        Assert.Equal(2, cart.Items[0].Quantity);
        Assert.Equal(productId, cart.Items[0].ProductId);
    }

    private static async Task<AuthResponse> RegisterAndLoginAsync(HttpClient client, string prefix)
    {
        var email = $"{prefix}-{Guid.NewGuid():N}@test.local";
        var request = new RegisterRequest
        {
            UserName = prefix,
            Email = email,
            Password = "MallDemo123"
        };

        var response = await client.PostAsJsonAsync("/api/auth/register", request);
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        return auth!;
    }
}

public sealed class MallApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = "mall-tests-" + Guid.NewGuid().ToString("N");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["UseInMemoryDatabase"] = "true",
                ["InMemoryDatabaseName"] = _databaseName
            });
        });
    }
}

file sealed class TestHostEnvironment(string environmentName) : IHostEnvironment
{
    public string EnvironmentName { get; set; } = environmentName;
    public string ApplicationName { get; set; } = "Mall.Tests";
    public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
    public IFileProvider ContentRootFileProvider { get; set; } = new PhysicalFileProvider(AppContext.BaseDirectory);
}