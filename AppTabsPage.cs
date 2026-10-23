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

        NavigationPage.SetTitleView(sales, BrandHeader());
        var inventory = new InventoryEntryPage(database);
        NavigationPage.SetTitleView(inventory, BrandHeader());
        var settings = new SettingsPage(database, sales);
        NavigationPage.SetTitleView(settings, BrandHeader());

        Children.Add(new NavigationPage(sales)
        {
            Title = "فروش",
            BarBackgroundColor = Color.FromArgb("#0733AA"),
            BarTextColor = Colors.White
        });
        Children.Add(new NavigationPage(inventory)
        {
            Title = "ثبت ورودی کالا",
            BarBackgroundColor = Color.FromArgb("#0733AA"),
            BarTextColor = Colors.White
        });
        Children.Add(new NavigationPage(settings)
        {
            Title = "تنظیمات",
            BarBackgroundColor = Color.FromArgb("#0733AA"),
            BarTextColor = Colors.White
        });
        CurrentPage = Children[0];
    }

    private static View BrandHeader()
    {
        return new HorizontalStackLayout
        {
            FlowDirection = FlowDirection.RightToLeft,
            Spacing = 9,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Image { Source = "maal_brand.svg", WidthRequest = 33, HeightRequest = 33, Aspect = Aspect.AspectFit },
                new Label
                {
                    Text = "مال | Maal",
                    FontSize = 19,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Colors.White,
                    VerticalTextAlignment = TextAlignment.Center
                }
            }
        };
    }
}
