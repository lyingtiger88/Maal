using AdvancedShoppingApp.Services;

namespace AdvancedShoppingApp;

/// <summary>Primary three-tab navigation shared by Android, iOS, and Windows.</summary>
public sealed class AppTabsPage : TabbedPage
{
    public AppTabsPage(StoreDatabase database, MainPage sales)
    {
        Title = "مال | Maal";
        BarBackgroundColor = Color.FromArgb("#0733AA");
        BarTextColor = Colors.White;
        SelectedTabColor = Colors.White;
        UnselectedTabColor = Color.FromArgb("#B9D2FF");

        Children.Add(new NavigationPage(sales)
        {
            Title = "فروش",
            BarBackgroundColor = Color.FromArgb("#0733AA"),
            BarTextColor = Colors.White
        });
        Children.Add(new NavigationPage(new InventoryEntryPage(database))
        {
            Title = "ثبت ورودی کالا",
            BarBackgroundColor = Color.FromArgb("#0733AA"),
            BarTextColor = Colors.White
        });
        Children.Add(new NavigationPage(new SettingsPage(database, sales))
        {
            Title = "تنظیمات",
            BarBackgroundColor = Color.FromArgb("#0733AA"),
            BarTextColor = Colors.White
        });
        CurrentPage = Children[0];
    }
}
