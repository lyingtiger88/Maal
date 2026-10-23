using AdvancedShoppingApp.Services;

namespace AdvancedShoppingApp;

public partial class App : Application
{
    public App(MainPage sales, StoreDatabase db)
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
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    MainPage = complete == "true" ? new AppTabsPage(db, sales) : new NavigationPage(new WelcomePage(db, sales));
                });
            }
            catch
            {
                MainThread.BeginInvokeOnMainThread(() => MainPage = new NavigationPage(new WelcomePage(db, sales)));
            }
        }
    }
}
