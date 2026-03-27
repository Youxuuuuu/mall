using Microsoft.JSInterop;

namespace Mall.Client.Services;

public sealed class BrowserStorageService(IJSRuntime jsRuntime)
{
    public ValueTask<string?> GetItemAsync(string key)
        => jsRuntime.InvokeAsync<string?>("mallStorage.get", key);

    public ValueTask SetItemAsync(string key, string value)
        => jsRuntime.InvokeVoidAsync("mallStorage.set", key, value);

    public ValueTask RemoveItemAsync(string key)
        => jsRuntime.InvokeVoidAsync("mallStorage.remove", key);
}
