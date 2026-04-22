using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Mall.Client.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<Mall.Client.App>("#app");

var apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? "https://localhost:7243/";
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(apiBaseUrl) });
builder.Services.AddAuthorizationCore();
builder.Services.AddScoped<BrowserStorageService>();
builder.Services.AddScoped<JwtAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<JwtAuthenticationStateProvider>());
builder.Services.AddScoped<AuthenticationService>();
builder.Services.AddScoped<CatalogService>();
builder.Services.AddScoped<CartApiService>();
builder.Services.AddScoped<FavoriteApiService>();

await builder.Build().RunAsync();