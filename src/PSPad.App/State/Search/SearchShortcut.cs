using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace PSPad.App.State.Search;

public sealed class SearchShortcut(IJSRuntime js, NavigationManager navigation) : IAsyncDisposable
{
    IJSObjectReference? _module;
    DotNetObjectReference<SearchShortcut>? _self;

    public async Task StartAsync()
    {
        if (_self is not null)
        {
            return;
        }

        _self = DotNetObjectReference.Create(this);
        await (await ModuleAsync()).InvokeVoidAsync("subscribe", _self);
    }

    public async Task FocusAsync() => await (await ModuleAsync()).InvokeAsync<bool>("focusField");

    public async Task RevealAsync(string elementId) => await (await ModuleAsync()).InvokeVoidAsync("reveal", elementId);

    [JSInvokable]
    public void OpenSearch() => navigation.NavigateTo(SearchQuery.Path);

    public async ValueTask DisposeAsync()
    {
        _self?.Dispose();

        if (_module is not null)
        {
            try
            {
                await _module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
            }
        }
    }

    async Task<IJSObjectReference> ModuleAsync() =>
        _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/searchShortcut.js");
}
