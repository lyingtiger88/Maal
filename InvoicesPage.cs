using AdvancedShoppingApp.Models;
using Microsoft.Maui.Controls.Shapes;
using AdvancedShoppingApp.Services;

namespace AdvancedShoppingApp;

public sealed class InvoicesPage : ContentPage
{
    private readonly StoreDatabase _database;
    private readonly SearchBar _search = new()
    {
        Placeholder = "جستجوی شماره فاکتور...",
        FontSize = 13,
        HeightRequest = 43,
        BackgroundColor = Colors.White,
        TextColor = Color.FromArgb("#292522"),
        PlaceholderColor = Color.FromArgb("#A79B91")
    };
    private readonly Picker _paymentFilter = new()
    {
        Title = "همه روش‌های پرداخت",
        FontSize = 12,
        TextColor = Color.FromArgb("#51483F"),
        BackgroundColor = Colors.White,
        HeightRequest = 42
    };
    private readonly CollectionView _items = new()
    {
        SelectionMode = SelectionMode.None,
        ItemSizingStrategy = ItemSizingStrategy.MeasureAllItems
    };
    private readonly Label _count = new() { FontSize = 11, TextColor = Color.FromArgb("#8B8178") };
    private List<Sale> _sales = new();

    public InvoicesPage(StoreDatabase database)
    {
        _database = database;
        Title = "فاکتورها";
        FlowDirection = FlowDirection.RightToLeft;
        BackgroundColor = Color.FromArgb("#F7F5F2");

        _paymentFilter.Items.Add("همه روش‌ها");
        _paymentFilter.Items.Add("کارت‌خوان (پوز)");
        _paymentFilter.Items.Add("نقدی");
        _paymentFilter.Items.Add("نسیه");
        _paymentFilter.SelectedIndex = 0;
        _search.TextChanged += (_, _) => FilterInvoices();
        _paymentFilter.SelectedIndexChanged += (_, _) => FilterInvoices();

        _items.ItemsLayout = new LinearItemsLayout(ItemsLayoutOrientation.Vertical) { ItemSpacing = 8 };
        _items.ItemTemplate = new DataTemplate(() =>
        {
            var invoiceNumber = new Label { FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#292522") };
            invoiceNumber.SetBinding(Label.TextProperty, nameof(Sale.InvoiceNumber));
            var date = new Label { FontSize = 10, TextColor = Color.FromArgb("#8B8178") };
            date.SetBinding(Label.TextProperty, new Binding(nameof(Sale.SoldAtLocal), stringFormat: "{0:yyyy/MM/dd  HH:mm}"));
            var method = new Label { FontSize = 10, TextColor = Color.FromArgb("#B56A18") };
            method.SetBinding(Label.TextProperty, nameof(Sale.PaymentMethodTitle));
            var amount = new Label
            {
                FontSize = 13,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#D96B00"),
                HorizontalTextAlignment = TextAlignment.End
            };
            amount.SetBinding(Label.TextProperty, new Binding(nameof(Sale.TotalAmount), converter: new MoneyConverter()));

            var open = new Button
            {
                Text = "بازکردن",
                FontSize = 10,
                Padding = new Thickness(11, 5),
                HeightRequest = 32,
                CornerRadius = 9,
                BackgroundColor = Color.FromArgb("#FFF0E1"),
                TextColor = Color.FromArgb("#D96B00")
            };
            open.SetBinding(Button.CommandParameterProperty, new Binding("."));
            open.Clicked += async (_, _) =>
            {
                if (open.CommandParameter is Sale sale)
                    await Navigation.PushAsync(new InvoicePage(_database, sale));
            };

            var details = new VerticalStackLayout { Spacing = 3, Children = { invoiceNumber, date, method } };
            var actions = new VerticalStackLayout { Spacing = 5, HorizontalOptions = LayoutOptions.End, Children = { amount, open } };
            var row = new Grid
            {
                ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
                ColumnSpacing = 8,
                FlowDirection = FlowDirection.LeftToRight,
                Children = { details, actions }
            };
            Grid.SetColumn(actions, 1);

            return new Border
            {
                Padding = new Thickness(12, 10),
                Background = new SolidColorBrush(Colors.White),
                Stroke = new SolidColorBrush(Color.FromArgb("#F0E4D7")),
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(14) },
                Content = row
            };
        });

        var heading = new VerticalStackLayout
        {
            Spacing = 2,
            Children =
            {
                new Label { Text = "فاکتورها", FontSize = 21, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#292522") },
                _count
            }
        };
        var filters = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(new GridLength(0.8, GridUnitType.Star)) },
            ColumnSpacing = 8,
            Children = { _search, _paymentFilter }
        };
        Grid.SetColumn(_paymentFilter, 1);

        Content = new Grid
        {
            Padding = new Thickness(12, 10),
            RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) },
            RowSpacing = 10,
            Children = { heading, filters, _items }
        };
        Grid.SetRow(filters, 1);
        Grid.SetRow(_items, 2);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshPageAsync();
    }

    public async Task RefreshPageAsync()
    {
        try
        {
            _sales = await _database.GetRecentSalesAsync(100);
            FilterInvoices();
        }
        catch (Exception ex)
        {
            await DisplayAlert("فاکتورها", ex.Message, "باشه");
        }
    }

    private void FilterInvoices()
    {
        var term = _search.Text?.Trim() ?? "";
        var payment = _paymentFilter.SelectedIndex;
        var filtered = _sales.Where(s =>
            (term.Length == 0 || s.InvoiceNumber.Contains(term, StringComparison.OrdinalIgnoreCase)) &&
            (payment <= 0 ||
             payment == 1 && s.PaymentMethod == "POS" ||
             payment == 2 && s.PaymentMethod == "Cash" ||
             payment == 3 && s.PaymentMethod == "Credit"))
            .OrderByDescending(s => s.SoldAtUtc)
            .ToList();

        _items.ItemsSource = filtered;
        _count.Text = $"{filtered.Count} فاکتور";
    }
}