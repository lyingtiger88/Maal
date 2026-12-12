using AdvancedShoppingApp.Services;
using Microsoft.Maui.Controls.Shapes;

namespace AdvancedShoppingApp;

/// <summary>Mobile-first navigation with a persistent five-item bottom bar.</summary>
public sealed class AppTabsPage : ContentPage
{
    private readonly StoreDatabase _database;
    private readonly MainPage _sales;
    private readonly SalesHistoryPage _salesHistory;
    private readonly CustomersPage _customers;
    private readonly InvoicesPage _invoices;
    private readonly SettingsPage _settings;

    private readonly Grid _contentHost = new();
    private readonly Dictionary<string, NavigationPage> _tabs = new();
    private readonly Dictionary<string, (Border Border, Label Icon, Label Caption)> _navItems = new();

    public AppTabsPage(StoreDatabase database, MainPage sales)
    {
        _database = database;
        _sales = sales;
        _salesHistory = new SalesHistoryPage(database);
        _customers = new CustomersPage(database);
        _invoices = new InvoicesPage(database);
        _settings = new SettingsPage(database, sales);

        Title = "MAAL";
        FlowDirection = FlowDirection.RightToLeft;
        BackgroundColor = Color.FromArgb("#F7F5F2");

        AddTab("home", _sales);
        AddTab("sales", _salesHistory);
        AddTab("customers", _customers);
        AddTab("invoices", _invoices);
        AddTab("settings", _settings);

        var bottomNavigation = BuildBottomNavigation();
        var root = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto)
            },
            RowSpacing = 0,
            BackgroundColor = Color.FromArgb("#F7F5F2"),
            Children = { _contentHost, bottomNavigation }
        };
        Grid.SetRow(bottomNavigation, 1);
        Content = root;

        SelectTab("home", refresh: false);
    }

    private void AddTab(string key, Page page)
    {
        NavigationPage.SetHasNavigationBar(page, false);
        var navigation = new NavigationPage(page)
        {
            BarBackgroundColor = Colors.White,
            BarTextColor = Color.FromArgb("#292522")
        };
        navigation.IsVisible = key == "home";
        _tabs.Add(key, navigation);
        _contentHost.Children.Add(navigation);
    }

    private View BuildBottomNavigation()
    {
        var bar = new Grid
        {
            FlowDirection = FlowDirection.LeftToRight,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            },
            ColumnSpacing = 2,
            Padding = new Thickness(7, 6, 7, 7),
            BackgroundColor = Colors.White
        };

        // Home is placed at the right edge for the Persian RTL layout.
        AddNavItem(bar, "settings", "⚙", "تنظیمات", 0);
        AddNavItem(bar, "invoices", "▤", "فاکتورها", 1);
        AddNavItem(bar, "customers", "♙", "مشتریان", 2);
        AddNavItem(bar, "sales", "▧", "لیست فروش", 3);
        AddNavItem(bar, "home", "⌂", "خانه", 4);

        return new Border
        {
            Background = new SolidColorBrush(Colors.White),
            Stroke = new SolidColorBrush(Color.FromArgb("#EDE4DB")),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(17, 17, 0, 0) },
            Padding = 0,
            Content = bar
        };
    }

    private void AddNavItem(Grid bar, string key, string glyph, string caption, int column)
    {
        var icon = new Label
        {
            Text = glyph,
            FontSize = 19,
            TextColor = Color.FromArgb("#9A8D82"),
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center
        };
        var text = new Label
        {
            Text = caption,
            FontSize = 9,
            TextColor = Color.FromArgb("#8B8178"),
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center
        };
        var content = new VerticalStackLayout
        {
            Spacing = 1,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Center,
            Children = { icon, text }
        };
        var border = new Border
        {
            HeightRequest = 52,
            Padding = new Thickness(2, 4),
            Background = new SolidColorBrush(Colors.Transparent),
            Stroke = new SolidColorBrush(Colors.Transparent),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(13) },
            Content = content
        };
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => SelectTab(key);
        border.GestureRecognizers.Add(tap);

        _navItems[key] = (border, icon, text);
        bar.Children.Add(border);
        Grid.SetColumn(border, column);
    }

    public void SelectTab(string key) => SelectTab(key, refresh: true);

    private void SelectTab(string key, bool refresh)
    {
        if (!_tabs.ContainsKey(key)) return;

        foreach (var pair in _tabs)
            pair.Value.IsVisible = pair.Key == key;

        foreach (var pair in _navItems)
        {
            var selected = pair.Key == key;
            pair.Value.Border.Background = new SolidColorBrush(
                selected ? Color.FromArgb("#FFF0E1") : Colors.Transparent);
            pair.Value.Icon.TextColor = Color.FromArgb(selected ? "#E97800" : "#9A8D82");
            pair.Value.Caption.TextColor = Color.FromArgb(selected ? "#D96B00" : "#8B8178");
            pair.Value.Caption.FontAttributes = selected ? FontAttributes.Bold : FontAttributes.None;
        }

        if (refresh)
            _ = RefreshTabAsync(key);
    }

    private async Task RefreshTabAsync(string key)
    {
        try
        {
            switch (key)
            {
                case "home":
                    await _sales.RefreshPageAsync();
                    break;
                case "sales":
                    await _salesHistory.RefreshPageAsync();
                    break;
                case "customers":
                    await _customers.RefreshPageAsync();
                    break;
                case "invoices":
                    await _invoices.RefreshPageAsync();
                    break;
            }
        }
        catch
        {
            // The selected page owns its user-facing error messages.
        }
    }

    public async Task OpenInventoryAsync()
    {
        SelectTab("settings");
        await _tabs["settings"].PushAsync(new InventoryEntryPage(_database));
    }
}