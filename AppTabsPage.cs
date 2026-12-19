using AdvancedShoppingApp.Services;

namespace AdvancedShoppingApp;

/// <summary>Android bottom-tab navigation using Shell's native navigation stack.</summary>
public sealed class AppTabsPage : Shell
{
    private readonly StoreDatabase _database;
    private readonly MainPage _sales;
    private readonly SalesHistoryPage _salesHistory;
    private readonly CustomersPage _customers;
    private readonly InvoicesPage _invoices;
    private readonly SettingsPage _settings;

    private readonly TabBar _tabBar = new();
    private readonly Dictionary<string, Tab> _tabs = new();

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

        Shell.SetTabBarBackgroundColor(this, Colors.White);
        Shell.SetTabBarForegroundColor(this, Color.FromArgb("#E97800"));
        Shell.SetTabBarTitleColor(this, Color.FromArgb("#D96B00"));
        Shell.SetTabBarUnselectedColor(this, Color.FromArgb("#9A8D82"));

        AddTab("home", "خانه", "⌂", _sales);
        AddTab("sales", "لیست فروش", "▧", _salesHistory);
        AddTab("customers", "مشتریان", "♙", _customers);
        AddTab("invoices", "فاکتورها", "▤", _invoices);
        AddTab("settings", "تنظیمات", "⚙", _settings);

        Items.Add(_tabBar);
        SelectTab("home", refresh: false);
    }

    private void AddTab(string key, string title, string glyph, Page page)
    {
        // Shell owns tab navigation. NavigationPage must never be nested in Shell.
        Shell.SetNavBarIsVisible(page, false);

        var tab = new Tab
        {
            Title = title,
            Icon = new FontImageSource
            {
                Glyph = glyph,
                FontFamily = "sans-serif",
                Size = 22,
                Color = Color.FromArgb("#E97800")
            }
        };
        var shellContent = new ShellContent
        {
            Route = key + "-page",
            Content = page
        };
        Shell.SetNavBarIsVisible(shellContent, false);
        tab.Items.Add(shellContent);

        _tabs.Add(key, tab);
        _tabBar.Items.Add(tab);
    }

    public void SelectTab(string key) => SelectTab(key, refresh: true);

    private void SelectTab(string key, bool refresh)
    {
        if (!_tabs.TryGetValue(key, out var tab)) return;

        CurrentItem = _tabBar;
        _tabBar.CurrentItem = tab;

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
        await _settings.Navigation.PushAsync(new InventoryEntryPage(_database));
    }
}
