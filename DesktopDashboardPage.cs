using Microsoft.Maui.Controls.Shapes;
using AdvancedShoppingApp.Services;

namespace AdvancedShoppingApp;

public sealed class DesktopDashboardPage : ContentPage
{
    private readonly StoreDatabase _database;
    private readonly MainPage _mobileSales;
    private readonly DesktopSalesView _salesView;
    private readonly Label _storeName = new() { FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#172B4D") };
    private readonly Label _storeMeta = new() { FontSize = 11, TextColor = Color.FromArgb("#64748B") };
    private readonly Label _cashierName = new() { FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#172B4D") };
    private readonly Label _cashierMeta = new() { FontSize = 11, TextColor = Color.FromArgb("#64748B") };
    private readonly Grid _rootLayout;
    private readonly AbsoluteLayout _programMenuLayer;
    private readonly Border _programMenuPopup;
    private VisualElement? _programMenuAnchor;

    public DesktopDashboardPage(StoreDatabase database, MainPage mobileSales)
    {
        _database = database;
        _mobileSales = mobileSales;
        Title = "MAAL | داشبورد";
        NavigationPage.SetHasNavigationBar(this, false);
        FlowDirection = FlowDirection.RightToLeft;
        BackgroundColor = Color.FromArgb("#F3F6FB");

        _salesView = new DesktopSalesView(_database, this, page => Navigation.PushAsync(page));

        _rootLayout = new Grid
        {
            Padding = new Thickness(14, 12),
            RowSpacing = 12,
            RowDefinitions =
            {
                new RowDefinition(new GridLength(78)),
                new RowDefinition(GridLength.Star)
            },
            FlowDirection = FlowDirection.LeftToRight
        };

        var header = BuildHeader();
        _rootLayout.Children.Add(header);
        Grid.SetRow(header, 0);
        _rootLayout.Children.Add(_salesView);
        Grid.SetRow(_salesView, 1);

        _programMenuLayer = new AbsoluteLayout
        {
            IsVisible = false,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill,
            BackgroundColor = Colors.Transparent
        };
        var dismissSurface = new BoxView { Color = Colors.Transparent };
        var dismissTap = new TapGestureRecognizer();
        dismissTap.Tapped += (_, _) => HideProgramMenu();
        dismissSurface.GestureRecognizers.Add(dismissTap);
        _programMenuLayer.Children.Add(dismissSurface);
        AbsoluteLayout.SetLayoutBounds(dismissSurface, new Rect(0, 0, 1, 1));
        AbsoluteLayout.SetLayoutFlags(dismissSurface, AbsoluteLayoutFlags.All);

        _programMenuPopup = BuildProgramMenuPopup();
        _programMenuLayer.Children.Add(_programMenuPopup);
        AbsoluteLayout.SetLayoutBounds(_programMenuPopup, new Rect(0, 0, 300, 218));
        AbsoluteLayout.SetLayoutFlags(_programMenuPopup, AbsoluteLayoutFlags.None);

        _rootLayout.Children.Add(_programMenuLayer);
        Grid.SetRowSpan(_programMenuLayer, 2);
        Content = _rootLayout;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshHeaderAsync();
        await _salesView.RefreshAsync();
    }

    private View BuildHeader()
    {
        var brand = new HorizontalStackLayout
        {
            FlowDirection = FlowDirection.RightToLeft,
            Spacing = 10,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Image { Source = "maal_brand.svg", WidthRequest = 42, HeightRequest = 42, Aspect = Aspect.AspectFit },
                new VerticalStackLayout
                {
                    Spacing = 0,
                    VerticalOptions = LayoutOptions.Center,
                    Children =
                    {
                        new Label { Text = "MAAL", FontSize = 23, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#102A56") },
                        new Label { Text = "مدیریت فروشگاه و صندوق فروش", FontSize = 10, TextColor = Color.FromArgb("#64748B") }
                    }
                }
            }
        };

        var programMenuItem = NavItem("منوی برنامه", "\uE71D", () => Task.CompletedTask, pointerAction: ShowProgramMenu);
        _programMenuAnchor = programMenuItem;

        var navigation = new HorizontalStackLayout
        {
            FlowDirection = FlowDirection.RightToLeft,
            Spacing = 5,
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.Center,
            Children =
            {
                NavItem("داشبورد", "\uE80F", async () => { await _salesView.RefreshAsync(); }, true),
                programMenuItem,
                NavItem("تاریخچه", "\uE81C", OpenHistoryAsync),
                NavItem("محصولات موجود", "\uE719", OpenInventoryAsync),
                NavItem("تنظیمات برنامه", "\uE713", OpenSettingsAsync)
            }
        };

        var storeCard = new Border
        {
            Padding = new Thickness(11, 7),
            Background = new SolidColorBrush(Color.FromArgb("#F8FAFD")),
            Stroke = new SolidColorBrush(Color.FromArgb("#E2E8F0")),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(14) },
            Content = new HorizontalStackLayout
            {
                FlowDirection = FlowDirection.RightToLeft,
                Spacing = 8,
                VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    new Label { Text = "\uE7F4", FontFamily = "Segoe MDL2 Assets", FontSize = 21, TextColor = Color.FromArgb("#2457C5"), VerticalTextAlignment = TextAlignment.Center },
                    new VerticalStackLayout { Spacing = 1, Children = { _storeName, _storeMeta } }
                }
            }
        };

        var cashierCard = new Border
        {
            Padding = new Thickness(10, 7),
            Background = new SolidColorBrush(Color.FromArgb("#F8FAFD")),
            Stroke = new SolidColorBrush(Color.FromArgb("#E2E8F0")),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(14) },
            Content = new HorizontalStackLayout
            {
                FlowDirection = FlowDirection.RightToLeft,
                Spacing = 8,
                VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    new Border
                    {
                        WidthRequest = 36,
                        HeightRequest = 36,
                        Background = new SolidColorBrush(Color.FromArgb("#E8F0FF")),
                        StrokeThickness = 0,
                        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(18) },
                        Content = new Label { Text = "\uE77B", FontFamily = "Segoe MDL2 Assets", FontSize = 17, TextColor = Color.FromArgb("#2457C5"), HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center }
                    },
                    new VerticalStackLayout { Spacing = 1, Children = { _cashierName, _cashierMeta } }
                }
            }
        };

        var identity = new HorizontalStackLayout
        {
            FlowDirection = FlowDirection.RightToLeft,
            Spacing = 8,
            VerticalOptions = LayoutOptions.Center,
            Children = { storeCard, cashierCard }
        };

        var headerGrid = new Grid
        {
            Padding = new Thickness(14, 8),
            ColumnSpacing = 12,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            FlowDirection = FlowDirection.LeftToRight
        };
        headerGrid.Children.Add(identity);
        Grid.SetColumn(identity, 0);
        headerGrid.Children.Add(navigation);
        Grid.SetColumn(navigation, 1);
        headerGrid.Children.Add(brand);
        Grid.SetColumn(brand, 2);

        return new Border
        {
            Background = new SolidColorBrush(Colors.White),
            Stroke = new SolidColorBrush(Color.FromArgb("#E1E7F0")),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(18) },
            Content = headerGrid
        };
    }

    private View NavItem(string title, string glyph, Func<Task> action, bool selected = false, Action<Point?>? pointerAction = null)
    {
        var icon = new Label
        {
            Text = glyph,
            FontFamily = "Segoe MDL2 Assets",
            FontSize = 16,
            TextColor = selected ? Color.FromArgb("#2457C5") : Color.FromArgb("#64748B"),
            VerticalTextAlignment = TextAlignment.Center
        };
        var caption = new Label
        {
            Text = title,
            FontSize = 11,
            FontAttributes = selected ? FontAttributes.Bold : FontAttributes.None,
            TextColor = selected ? Color.FromArgb("#2457C5") : Color.FromArgb("#334155"),
            VerticalTextAlignment = TextAlignment.Center
        };
        var item = new Border
        {
            Padding = new Thickness(10, 7),
            HeightRequest = 42,
            Background = new SolidColorBrush(selected ? Color.FromArgb("#E8F0FF") : Colors.Transparent),
            Stroke = new SolidColorBrush(selected ? Color.FromArgb("#C9D9FF") : Colors.Transparent),
            StrokeThickness = selected ? 1 : 0,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(10) },
            Content = new HorizontalStackLayout
            {
                FlowDirection = FlowDirection.RightToLeft,
                Spacing = 7,
                VerticalOptions = LayoutOptions.Center,
                Children = { icon, caption }
            }
        };
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, args) =>
        {
            if (pointerAction is not null)
            {
                pointerAction(args.GetPosition(_rootLayout));
                return;
            }
            await action();
        };
        item.GestureRecognizers.Add(tap);
        return item;
    }

    private async Task RefreshHeaderAsync()
    {
        try
        {
            var store = await _database.GetSettingAsync("ui.storeName");
            var cashier = await _database.GetSettingAsync("ui.cashierName");
            var shiftLabel = await _database.GetSettingAsync("ui.cashierShift");
            var activeShift = await _database.GetOpenShiftAttendanceAsync();

            _storeName.Text = string.IsNullOrWhiteSpace(store) ? "فروشگاه مرکزی مال" : store;
            _storeMeta.Text = "مدیریت فروش و موجودی";
            _cashierName.Text = activeShift?.EmployeeName ??
                (string.IsNullOrWhiteSpace(cashier) ? "مدیر سیستم" : cashier);
            _cashierMeta.Text = activeShift is not null
                ? $"{activeShift.ShiftName} • شیفت فعال از {activeShift.StartedAtLocal:HH:mm}"
                : (string.IsNullOrWhiteSpace(shiftLabel) ? "صندوق فروش" : shiftLabel);
        }
        catch
        {
            _storeName.Text = "فروشگاه مرکزی مال";
            _storeMeta.Text = "مدیریت فروش و موجودی";
            _cashierName.Text = "مدیر سیستم";
            _cashierMeta.Text = "صندوق فروش";
        }
    }

    private void ShowProgramMenu(Point? pointerPosition)
    {
        var layerWidth = _programMenuLayer.Width;
        var layerHeight = _programMenuLayer.Height;
        if (layerWidth <= 0 || layerHeight <= 0)
            return;

        Point point;
        if (pointerPosition is Point clicked)
        {
            point = new Point(
                clicked.X - _rootLayout.Padding.Left,
                clicked.Y - _rootLayout.Padding.Top);
        }
        else
        {
            point = GetProgramMenuAnchorPoint();
        }

        const double edge = 8;
        const double popupHeight = 218;
        var popupWidth = Math.Min(300, Math.Max(220, layerWidth - edge * 2));
        var x = Math.Clamp(point.X - popupWidth / 2, edge, Math.Max(edge, layerWidth - popupWidth - edge));
        var y = point.Y + 10;

        if (y + popupHeight > layerHeight - edge)
            y = point.Y - popupHeight - 10;

        y = Math.Clamp(y, edge, Math.Max(edge, layerHeight - popupHeight - edge));

        _programMenuPopup.WidthRequest = popupWidth;
        AbsoluteLayout.SetLayoutBounds(_programMenuPopup, new Rect(x, y, popupWidth, popupHeight));
        _programMenuLayer.IsVisible = true;
    }

    private Point GetProgramMenuAnchorPoint()
    {
        if (_programMenuAnchor is null)
            return new Point(24, 24);

        double x = 0;
        double y = 0;
        Element? current = _programMenuAnchor;
        while (current is VisualElement visual && !ReferenceEquals(current, _rootLayout))
        {
            x += visual.X;
            y += visual.Y;
            current = visual.Parent;
        }

        return new Point(x + _programMenuAnchor.Width / 2, y + _programMenuAnchor.Height);
    }

    private Border BuildProgramMenuPopup()
    {
        var content = new VerticalStackLayout
        {
            Spacing = 7,
            FlowDirection = FlowDirection.RightToLeft,
            Children =
            {
                new Label
                {
                    Text = "منوی برنامه",
                    FontSize = 14,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#172B4D"),
                    Margin = new Thickness(2, 0, 2, 2)
                },
                ProgramMenuButton("مدیریت مشتریان و بدهکاران",
                    async () => await Navigation.PushAsync(new CustomersPage(_database))),
                ProgramMenuButton("پشتیبان‌گیری و بازیابی",
                    async () => await Navigation.PushAsync(new BackupPage(_database))),
                ProgramMenuButton("گزارش فروش",
                    async () => await Navigation.PushAsync(new SalesHistoryPage(_database))),
                ProgramMenuButton("بستن", () => Task.CompletedTask, true)
            }
        };

        return new Border
        {
            WidthRequest = 300,
            HeightRequest = 218,
            Padding = new Thickness(12),
            Background = new SolidColorBrush(Colors.White),
            Stroke = new SolidColorBrush(Color.FromArgb("#E1E7F0")),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(14) },
            Content = content
        };
    }

    private Button ProgramMenuButton(string title, Func<Task> action, bool neutral = false)
    {
        var button = new Button
        {
            Text = title,
            FontSize = 11,
            Padding = new Thickness(10, 5),
            HeightRequest = 35,
            CornerRadius = 8,
            HorizontalOptions = LayoutOptions.Fill,
            BackgroundColor = neutral ? Color.FromArgb("#F8FAFC") : Color.FromArgb("#F1F5F9"),
            TextColor = Color.FromArgb("#334155"),
            BorderColor = Color.FromArgb("#E2E8F0"),
            BorderWidth = 1
        };
        button.Clicked += async (_, _) =>
        {
            HideProgramMenu();
            await action();
        };
        return button;
    }

    private void HideProgramMenu() => _programMenuLayer.IsVisible = false;

    private Task OpenHistoryAsync() => Navigation.PushAsync(new SalesHistoryPage(_database));
    private Task OpenInventoryAsync() => Navigation.PushAsync(new InventoryEntryPage(_database));
    private Task OpenSettingsAsync() => Navigation.PushAsync(new SettingsPage(_database, _mobileSales));
}
