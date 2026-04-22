using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Xunit;
using static Microsoft.Playwright.Assertions;

namespace Mall.PlaywrightTests;

public sealed class MallClientSmokeTests
{
    private static readonly Uri DefaultClientUrl = new("http://localhost:5136/");
    private static readonly Uri DefaultApiUrl = new("http://localhost:5025/");

    private static Uri ClientUrl
        => GetUriFromEnv("MALL_CLIENT_URL") ?? DefaultClientUrl;

    private static Uri ApiUrl
        => GetUriFromEnv("MALL_API_URL") ?? DefaultApiUrl;

    [Fact]
    public async Task MainPages_Render_And_Navigate_Without_Errors()
    {
        await using var playwright = await Playwright.CreateAsync();

        var headless = GetBoolFromEnv("MALL_PLAYWRIGHT_HEADLESS", defaultValue: true);
        var slowMoMs = GetIntFromEnv("MALL_PLAYWRIGHT_SLOWMO_MS");

        var launchOptions = new BrowserTypeLaunchOptions
        {
            Headless = headless,
            Channel = GetPlaywrightChannel(),
            SlowMo = slowMoMs
        };

        await using var browser = await playwright.Chromium.LaunchAsync(launchOptions);
        await using var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = ClientUrl.ToString(),
            IgnoreHTTPSErrors = true,
            ViewportSize = headless ? new ViewportSize { Width = 1440, Height = 900 } : null
        });

        var page = await context.NewPageAsync();
        using var diagnostics = new PageDiagnostics(page, new[] { ClientUrl, ApiUrl });

        await GoToAndWaitForShellAsync(page, "/");
        await AssertCommonLayoutAsync(page);
        await AssertHomePageAsync(page);
        diagnostics.AssertNoErrors("home loaded");

        await OpenAndCloseAuthDialogAsync(page);
        diagnostics.AssertNoErrors("auth dialog opened/closed");

        await NavigateViaTopNavAsync(page, "我的收藏", "/favorites");
        await AssertFavoritesPageAsync(page);
        diagnostics.AssertNoErrors("favorites loaded");

        await NavigateViaTopNavAsync(page, "购物车", "/cart");
        await AssertCartPageAsync(page);
        diagnostics.AssertNoErrors("cart loaded");

        var pauseAfterMs = GetIntFromEnv("MALL_PLAYWRIGHT_PAUSE_AFTER_MS");
        if (pauseAfterMs is > 0)
        {
            await page.WaitForTimeoutAsync(pauseAfterMs.Value);
        }
    }

    private async Task GoToAndWaitForShellAsync(IPage page, string path)
    {
        var target = new Uri(ClientUrl, path);
        await page.GotoAsync(target.ToString(), new PageGotoOptions { WaitUntil = WaitUntilState.Load });
        await page.Locator(".shell").WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 30_000
        });
    }

    private static async Task NavigateViaTopNavAsync(IPage page, string linkText, string expectedPath)
    {
        await page.GetByRole(AriaRole.Link, new() { Name = linkText }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex($".*{Regex.Escape(expectedPath)}$"));
        await Expect(page.Locator(".shell-content")).ToBeVisibleAsync();
    }

    private static async Task AssertCommonLayoutAsync(IPage page)
    {
        await Expect(page.Locator(".shell-header .brand-title")).ToHaveTextAsync("Mellow Market");
        await Expect(page.GetByRole(AriaRole.Link, new() { Name = "商品页" })).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Link, new() { Name = "我的收藏" })).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Link, new() { Name = "购物车" })).ToBeVisibleAsync();

        await Expect(page.Locator("#blazor-error-ui")).Not.ToBeVisibleAsync();
    }

    private static async Task AssertHomePageAsync(IPage page)
    {
        await Expect(page.Locator(".hero-panel h2")).ToContainTextAsync("温柔");
        await Expect(page.Locator("#catalog")).ToBeVisibleAsync();
    }

    private static async Task AssertFavoritesPageAsync(IPage page)
    {
        await Expect(page.Locator(".section-head .eyebrow")).ToHaveTextAsync("我的收藏");
        await Expect(page.Locator(".section-head h1")).ToContainTextAsync("收藏");
    }

    private static async Task AssertCartPageAsync(IPage page)
    {
        await Expect(page.Locator(".section-head.cart-head .eyebrow")).ToHaveTextAsync("购物车");
        await Expect(page.Locator(".section-head.cart-head h1")).ToContainTextAsync("购物车");
    }

    private static async Task OpenAndCloseAuthDialogAsync(IPage page)
    {
        await page.GetByRole(AriaRole.Button, new() { Name = "登录 / 注册" }).ClickAsync();
        await Expect(page.Locator(".auth-dialog")).ToBeVisibleAsync();

        var backdrop = page.Locator(".modal-backdrop");
        await backdrop.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        await backdrop.ClickAsync(new LocatorClickOptions { Position = new Position { X = 10, Y = 10 } });

        await Expect(page.Locator(".auth-dialog")).Not.ToBeVisibleAsync();
    }

    private static Uri? GetUriFromEnv(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (!value.EndsWith("/", StringComparison.Ordinal))
        {
            value += "/";
        }

        return Uri.TryCreate(value, UriKind.Absolute, out var uri) ? uri : null;
    }

    private static string GetPlaywrightChannel()
        => Environment.GetEnvironmentVariable("MALL_PLAYWRIGHT_CHANNEL") ?? "msedge";

    private static bool GetBoolFromEnv(string name, bool defaultValue)
    {
        var value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(value))
        {
            return defaultValue;
        }

        return value.Trim() switch
        {
            "1" => true,
            "0" => false,
            _ => bool.TryParse(value, out var parsed) ? parsed : defaultValue
        };
    }

    private static int? GetIntFromEnv(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return int.TryParse(value, out var parsed) && parsed >= 0 ? parsed : null;
    }
}
