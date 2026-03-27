using System.Net.Http.Headers;
using System.Net.Http.Json;
using Mall.Contracts.Auth;
using Mall.Contracts.Cart;
using Mall.Contracts.Catalog;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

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

        var products = await client1.GetFromJsonAsync<List<ProductDto>>("/api/products");
        Assert.NotNull(products);
        var product = products!.First();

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
    public async Task Products_Endpoint_Returns_Seeded_Data()
    {
        using var client = _factory.CreateClient();

        var products = await client.GetFromJsonAsync<List<ProductDto>>("/api/products");

        Assert.NotNull(products);
        Assert.True(products!.Count >= 8);
        Assert.Contains(products, product => product.Name.Contains("¼üÅÌ"));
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
