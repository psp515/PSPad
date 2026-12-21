using Microsoft.AspNetCore.Components;

namespace PSPad.App.State;

public sealed class PageHeader
{
    public string Title { get; private set; } = "";

    public string? Subtitle { get; private set; }

    public string? BackHref { get; private set; }

    public string? BackLabel { get; private set; }

    public string? Icon { get; private set; }

    public RenderFragment? Actions { get; private set; }

    public RenderFragment? Overflow { get; private set; }

    public event Action? Changed;

    public void Set(string title, string? subtitle, string? backHref, string? backLabel = null, string? icon = null,
        RenderFragment? actions = null, RenderFragment? overflow = null)
    {
        if (title == Title && subtitle == Subtitle && backHref == BackHref && backLabel == BackLabel && icon == Icon
            && actions is null && Actions is null && overflow is null && Overflow is null)
        {
            return;
        }

        Title = title;
        Subtitle = subtitle;
        BackHref = backHref;
        BackLabel = backLabel;
        Icon = icon;
        Actions = actions;
        Overflow = overflow;
        Changed?.Invoke();
    }
}
