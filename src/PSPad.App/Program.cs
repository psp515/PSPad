using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor;
using MudBlazor.Services;
using PSPad.Abstractions;
using PSPad.App;
using PSPad.App.Api;
using PSPad.App.Auth;
using PSPad.App.Live;
using PSPad.App.Localization;
using PSPad.App.Push;
using PSPad.App.State;
using PSPad.App.State.Dispatch;
using PSPad.App.State.Investments;
using PSPad.App.State.Outbox;
using PSPad.App.State.Points;
using PSPad.App.State.Replica;
using PSPad.App.State.Search;
using PSPad.App.State.Viewport;
using PSPad.App.Statistics;
using PSPad.App.Sync;
using PSPad.App.Theme;
using PSPad.App.Updates;
using PSPad.Module.Presentation;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddMudServices(config => SmallMessages.Configure(config.SnackbarConfiguration));
builder.Services.AddLocalization();
builder.Services.AddTransient<MudLocalizer, PSPadMudLocalizer>();
builder.Services.AddSingleton<LanguagePreference>();

builder.Services.AddOidcAuthentication(options =>
{
    builder.Configuration.Bind("Keycloak", options.ProviderOptions);
    options.ProviderOptions.ResponseType = "code";
    options.ProviderOptions.DefaultScopes.Add("email");
});

var keycloakAuthority = builder.Configuration["Keycloak:Authority"]!;
var keycloakClientId = builder.Configuration["Keycloak:ClientId"]!;

builder.Services.AddSingleton<ILocalSessionStore, LocalSessionStore>();
var stalledRequestLimit = TimeSpan.FromSeconds(10);

builder.Services.AddSingleton(services => new TokenRefresher(
    new HttpClient { Timeout = stalledRequestLimit },
    services.GetRequiredService<IClock>(), keycloakAuthority, keycloakClientId));
builder.Services.AddSingleton(new KeycloakTokenRevoker(
    new HttpClient { Timeout = stalledRequestLimit }, keycloakAuthority, keycloakClientId));
builder.Services.AddScoped<SessionBootstrapper>();
builder.Services.AddSingleton<SignInFailure>();

builder.Services.AddScoped<IRemoteAuthenticationService<RemoteAuthenticationState>>(services =>
    services.GetServices<AuthenticationStateProvider>()
        .OfType<IRemoteAuthenticationService<RemoteAuthenticationState>>()
        .Single());

builder.Services.AddScoped<IAccessTokenProvider>(services =>
    services.GetServices<AuthenticationStateProvider>()
        .OfType<IAccessTokenProvider>()
        .Single());

builder.Services.AddSingleton<LocalAuthenticationStateProvider>();
builder.Services.AddSingleton<AuthenticationStateProvider>(
    services => services.GetRequiredService<LocalAuthenticationStateProvider>());
builder.Services.AddScoped<SessionAuthorizationHandler>();
builder.Services.AddScoped<LocalDeviceData>();
builder.Services.AddScoped<LocalSignOut>();
builder.Services.AddScoped<LocalAccountDeletion>();

builder.Services.AddScoped<IReplica, IndexedDbReplica>();
builder.Services.AddScoped<IOutbox, IndexedDbOutbox>();
builder.Services.AddScoped(typeof(IDocumentStore<>), typeof(ReplicaDocumentStore<>));
builder.Services.AddScoped<IViewTargets, StoreViewTargets>();
builder.Services.AddScoped<ReplicaUnitOfWork>();
builder.Services.AddScoped<IUnitOfWork>(services => services.GetRequiredService<ReplicaUnitOfWork>());
builder.Services.AddSingleton<IClock, BrowserClock>();
builder.Services.AddScoped<CommandSender>();
builder.Services.AddScoped<ISnapshotCache, SnapshotCache>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IQuoteStore, QuoteStore>();
builder.Services.AddScoped<IInvestmentQuotes, QuoteBook>();
builder.Services.AddScoped<InvestmentQuery>();
builder.Services.AddScoped<PointsQuery>();
builder.Services.AddScoped<GoalStatusUndo>();
builder.Services.AddScoped<ReplicaOwnership>();
builder.Services.AddTransient<IViewport, BrowserViewport>();
builder.Services.AddTransient<IBreakpoints, BrowserBreakpoints>();
builder.Services.AddScoped<Clipboard>();
builder.Services.AddPSPadCommands();

var apiBaseAddress = builder.Configuration["Api:BaseAddress"]!;

builder.Services.AddSingleton<ServerReachability>();
builder.Services.AddScoped<ServerReachabilityHandler>();

// The browser's runtime reads its zone from Intl, so Local is the user's zone here.
builder.Services.AddSingleton(_ => new BrowserTimeZone(TimeZoneInfo.Local.Id));
builder.Services.AddTransient<TimeZoneHintHandler>();

builder.Services.AddHttpClient<PSPadApiClient>(client => client.BaseAddress = new Uri(apiBaseAddress))
    .AddHttpMessageHandler<ServerReachabilityHandler>()
    .AddHttpMessageHandler<TimeZoneHintHandler>()
    .AddHttpMessageHandler<SessionAuthorizationHandler>()
    .AddHttpMessageHandler(() => new StalledRequestHandler(stalledRequestLimit));

builder.Services.AddHttpClient<PublicSnapshotsClient>(client => client.BaseAddress = new Uri(apiBaseAddress))
    .AddHttpMessageHandler<ServerReachabilityHandler>()
    .AddHttpMessageHandler(() => new StalledRequestHandler(stalledRequestLimit));

builder.Services.AddHttpClient<ILiveStream, LiveStreamClient>(client =>
    {
        client.BaseAddress = new Uri(apiBaseAddress);
        client.Timeout = Timeout.InfiniteTimeSpan;
    })
    .AddHttpMessageHandler<ServerReachabilityHandler>()
    .AddHttpMessageHandler<SessionAuthorizationHandler>()
    .AddHttpMessageHandler(() => new StalledRequestHandler(stalledRequestLimit));

// An unreachable server is a supported state here, not a fault worth a stack trace per request.
builder.Logging.AddFilter("System.Net.Http.HttpClient", LogLevel.Warning);

builder.Services.AddScoped<AppState>();
builder.Services.AddScoped<ThemePreference>();
builder.Services.AddScoped<CardCollapseState>();
builder.Services.AddScoped<ListScreenState>();
builder.Services.AddScoped<NavGroupState>();
builder.Services.AddScoped<LastArea>();
builder.Services.AddScoped<ReplicaSearch>();
builder.Services.AddScoped<SearchSelection>();
builder.Services.AddScoped<SearchOrigin>();
builder.Services.AddScoped<SearchShortcut>();
builder.Services.AddScoped<ListPathsLoader>();
builder.Services.AddScoped<ISearchSource, AreaSearchSource>();
builder.Services.AddScoped<ISearchSource, ListSearchSource>();
builder.Services.AddScoped<ISearchSource, TaskSearchSource>();
builder.Services.AddScoped<ISearchSource, GoalSearchSource>();
builder.Services.AddScoped<ISearchSource, BudgetSearchSource>();
builder.Services.AddScoped<ISearchSource, PortfolioSearchSource>();
builder.Services.AddScoped<ISearchSource, ReferenceItemSearchSource>();
builder.Services.AddScoped<ISearchSource, InboxSearchSource>();
builder.Services.AddScoped<ISearchSource, HabitSearchSource>();
builder.Services.AddScoped<ISearchSource, EntrySearchSource>();
builder.Services.AddScoped(SearchIndexFactory.Create);
builder.Services.AddScoped<SidebarCounts>();
builder.Services.AddScoped<PageHeader>();
builder.Services.AddScoped<StatusBelts>();
builder.Services.AddScoped<StatisticsCache>();
builder.Services.AddScoped<IStatisticsSource>(sp => sp.GetRequiredService<PSPadApiClient>());
builder.Services.AddScoped<ISyncApi>(sp => sp.GetRequiredService<PSPadApiClient>());
builder.Services.AddScoped<ILanguageApi>(sp => sp.GetRequiredService<PSPadApiClient>());
builder.Services.AddScoped<ISnapshotsApi>(sp => sp.GetRequiredService<PSPadApiClient>());
builder.Services.AddScoped<INbpRates>(sp => sp.GetRequiredService<PSPadApiClient>());
builder.Services.AddScoped<IQuoteSource>(sp => sp.GetRequiredService<PSPadApiClient>());
builder.Services.AddScoped<IListSharingApi>(sp => sp.GetRequiredService<PSPadApiClient>());
builder.Services.AddScoped<IBudgetSharingApi>(sp => sp.GetRequiredService<PSPadApiClient>());
builder.Services.AddScoped<IPushApi>(sp => sp.GetRequiredService<PSPadApiClient>());
builder.Services.AddScoped<IServerProbe, BrowserServerProbe>();
builder.Services.AddScoped<IConnectivity, BrowserConnectivity>();
builder.Services.AddScoped<IAppUpdates, BrowserAppUpdates>();
builder.Services.AddScoped<IPushDevice, BrowserPushDevice>();
builder.Services.AddScoped<PushRefresh>();
builder.Services.AddScoped<SyncService>();
builder.Services.AddScoped<SyncCoordinator>();
builder.Services.AddScoped<ISyncTrigger>(sp => sp.GetRequiredService<SyncCoordinator>());
builder.Services.AddScoped<ISyncStatus>(sp => sp.GetRequiredService<SyncCoordinator>());
builder.Services.AddScoped<IPageVisibility, BrowserPageVisibility>();
builder.Services.AddSingleton(LiveTiming.Default);
builder.Services.AddScoped<LiveUpdates>();

var host = builder.Build();
var bootLogger = host.Services.GetRequiredService<ILogger<Program>>();

try
{
    await host.Services.GetRequiredService<LanguagePreference>().InitialiseAsync();
}
catch (Exception exception)
{
    bootLogger.LogWarning("Language bootstrap failed: {Reason}", exception.Message);
}

// Any bootstrap failure must still reveal the app: a held splash is an unrecoverable
// blank screen, so nothing below is allowed to escape and skip host.RunAsync().
try
{
    var bootstrapper = host.Services.GetRequiredService<SessionBootstrapper>();
    await bootstrapper.StartAsync();
}
catch (Exception exception)
{
    bootLogger.LogWarning("Session bootstrap failed: {Reason}", exception.Message);
}

await host.RunAsync();
