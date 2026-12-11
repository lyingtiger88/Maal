using AdvancedShoppingApp.Services;

namespace AdvancedShoppingApp;

public partial class App : Application
{
    public App(MainPage sales, StoreDatabase db, SubscriptionService subscriptionService)
    {
        InitializeComponent();
        MainPage = new NavigationPage(new ContentPage { BackgroundColor = Colors.White });
        _ = StartAsync();
        async Task StartAsync()
        {
            try
            {
                Money.SetUnit(await db.GetSettingAsync("ui.currency"));
                var complete = await db.GetSettingAsync("startup.completed");
                var subscription = await subscriptionService.GetStatusAsync();
                var startPage = complete == "true"
                    ? CreateHomePage(db, sales)
                    : new NavigationPage(new WelcomePage(db, sales));

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    MainPage = startPage;
                    if (!subscription.CanWrite)
                        _ = startPage.DisplayAlert("MAAL", subscription.GetMessage("fa"), "باشه");
                });

                _ = MonitorZarrIntegrationAsync(db, subscriptionService);
                if (subscription.CanWrite)
                    _ = MonitorSubscriptionAsync(startPage, subscriptionService);
            }
            catch
            {
                MainThread.BeginInvokeOnMainThread(() => MainPage = new NavigationPage(new WelcomePage(db, sales)));
            }
        }
    }

    // AndroidX tracing packages are version-aligned and scoped to the Android target in AdvancedShoppingApp.csproj.
    private static async Task MonitorZarrIntegrationAsync(
        StoreDatabase database,
        SubscriptionService subscriptionService)
    {
        var integration = new ZarrIntegrationService(database);

        while (true)
        {
            var subscription = await subscriptionService.GetStatusAsync();
            if (subscription.CanWrite)
            {
                try
                {
                    if (await integration.HasConnectionAsync())
                        await integration.SyncAsync();
                }
                catch
                {
                    // Keep the POS responsive. The next interval retries; the
                    // Settings page exposes the last successful synchronization.
                }
            }

            await Task.Delay(TimeSpan.FromMinutes(15));
        }
    }

    private static async Task MonitorSubscriptionAsync(Page page, SubscriptionService subscriptionService)
    {
        while (true)
        {
            await Task.Delay(TimeSpan.FromSeconds(5));

            var status = await subscriptionService.GetStatusAsync();
            if (status.CanWrite)
                continue;

            MainThread.BeginInvokeOnMainThread(() =>
            {
                _ = page.DisplayAlert("MAAL", status.GetMessage("fa"), "باشه");
            });
            return;
        }
    }

    public static Page CreateHomePage(StoreDatabase database, MainPage mobileSales)
    {
#if WINDOWS
        return new NavigationPage(new DesktopDashboardPage(database, mobileSales));
#else
        return new AppTabsPage(database, mobileSales);
#endif
    }
}