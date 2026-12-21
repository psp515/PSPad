using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PSPad.App.State.Dispatch;
using PSPad.App.Sync;

namespace PSPad.App.State.Search;

public static class SearchIndexFactory
{
    public static SearchIndex Create(IServiceProvider services)
    {
        var index = new SearchIndex(
            services.GetServices<ISearchSource>(), services.GetRequiredService<ILogger<SearchIndex>>());

        services.GetRequiredService<SyncCoordinator>().Changed += index.Invalidate;
        services.GetRequiredService<CommandSender>().Sent += index.Invalidate;
        return index;
    }
}
