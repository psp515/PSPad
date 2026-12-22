using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace PSPad.App.State.Search;

public sealed class SearchOrigin : IDisposable
{
    NavigationManager? _navigation;

    public string Path { get; private set; } = "";

    public void Watch(NavigationManager navigation)
    {
        if (_navigation is not null)
        {
            return;
        }

        _navigation = navigation;
        navigation.LocationChanged += OnLocationChanged;
        Record(navigation.ToBaseRelativePath(navigation.Uri));
    }

    public void Record(string baseRelativePath)
    {
        if (!SearchQuery.IsSearch(baseRelativePath))
        {
            Path = baseRelativePath;
        }
    }

    void OnLocationChanged(object? sender, LocationChangedEventArgs args) =>
        Record(_navigation!.ToBaseRelativePath(args.Location));

    public void Dispose()
    {
        if (_navigation is not null)
        {
            _navigation.LocationChanged -= OnLocationChanged;
        }
    }
}
