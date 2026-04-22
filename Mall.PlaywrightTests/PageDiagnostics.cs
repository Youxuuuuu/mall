using System.Collections.Concurrent;
using System.Text;
using Microsoft.Playwright;
using Xunit;

namespace Mall.PlaywrightTests;

internal sealed class PageDiagnostics : IDisposable
{
    private readonly IPage page;
    private readonly HashSet<string> trackedOrigins;
    private readonly ConcurrentQueue<string> consoleErrors = new();
    private readonly ConcurrentQueue<string> pageErrors = new();
    private readonly ConcurrentQueue<string> requestFailures = new();
    private readonly ConcurrentQueue<string> badResponses = new();

    public PageDiagnostics(IPage page, IEnumerable<Uri> trackedBaseUrls)
    {
        this.page = page;
        trackedOrigins = trackedBaseUrls
            .Select(static uri => new Uri(uri.GetLeftPart(UriPartial.Authority)).ToString().TrimEnd('/'))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        page.Console += HandleConsole;
        page.PageError += HandlePageError;
        page.RequestFailed += HandleRequestFailed;
        page.Response += HandleResponse;
    }

    public void Dispose()
    {
        page.Console -= HandleConsole;
        page.PageError -= HandlePageError;
        page.RequestFailed -= HandleRequestFailed;
        page.Response -= HandleResponse;
    }

    public void AssertNoErrors(string context)
    {
        var message = BuildMessage(context);
        Assert.True(message is null, message);
    }

    private void HandleConsole(object? sender, IConsoleMessage message)
    {
        if (string.Equals(message.Type, "error", StringComparison.OrdinalIgnoreCase))
        {
            consoleErrors.Enqueue(message.Text);
        }
    }

    private void HandlePageError(object? sender, string message)
    {
        pageErrors.Enqueue(message);
    }

    private void HandleRequestFailed(object? sender, IRequest request)
    {
        if (!ShouldTrack(request.Url))
        {
            return;
        }

        requestFailures.Enqueue($"{request.Method} {request.Url} ({request.Failure})");
    }

    private void HandleResponse(object? sender, IResponse response)
    {
        if (!ShouldTrack(response.Url))
        {
            return;
        }

        if (response.Status >= 400)
        {
            badResponses.Enqueue($"{response.Status} {response.Request.Method} {response.Url}");
        }
    }

    private bool ShouldTrack(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return false;
        }

        var origin = $"{uri.Scheme}://{uri.Host}:{uri.Port}";
        return trackedOrigins.Contains(origin);
    }

    private string? BuildMessage(string context)
    {
        if (consoleErrors.IsEmpty && pageErrors.IsEmpty && requestFailures.IsEmpty && badResponses.IsEmpty)
        {
            return null;
        }

        var builder = new StringBuilder();
        builder.AppendLine($"Playwright diagnostics failed: {context}");

        AppendList(builder, "Console errors", consoleErrors);
        AppendList(builder, "Page errors", pageErrors);
        AppendList(builder, "Request failures", requestFailures);
        AppendList(builder, "HTTP >= 400", badResponses);

        return builder.ToString();
    }

    private static void AppendList(StringBuilder builder, string title, ConcurrentQueue<string> values)
    {
        if (values.IsEmpty)
        {
            return;
        }

        builder.AppendLine();
        builder.AppendLine($"{title}:");

        foreach (var value in values.Distinct(StringComparer.OrdinalIgnoreCase).Take(20))
        {
            builder.Append("  - ").AppendLine(value);
        }
    }
}

