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
                    ? (Page)new AppTabsPage(db, sales)
                    : new NavigationPage(new WelcomePage(db, sales));

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    MainPage = startPage;
                    if (!subscription.CanWrite)
                        _ = startPage.DisplayAlert("MAAL", subscription.GetMessage("fa"), "باشه");
                });
            }
            catch
            {
                MainThread.BeginInvokeOnMainThread(() => MainPage = new NavigationPage(new WelcomePage(db, sales)));
            }
        }
    }
}
