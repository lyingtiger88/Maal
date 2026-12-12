using Microsoft.Maui.Controls.Shapes;
using AdvancedShoppingApp.Models;
using AdvancedShoppingApp.Services;

namespace AdvancedShoppingApp;

public sealed class SalesHistoryPage : ContentPage
{
    private readonly StoreDatabase _database;
    private readonly CollectionView _salesView = new()
    {
        SelectionMode = SelectionMode.None,
        ItemSizingStrategy = ItemSizingStrategy.MeasureAllItems
    };
    private readonly Label _countLabel = new() { FontSize = 12, TextColor = Color.FromArgb("#64748B") };

    public SalesHistoryPage(StoreDatabase database)
    {
        _database = database;
        Title = "لیست فروش";
        FlowDirection = FlowDirection.RightToLeft;
        BackgroundColor = Color.FromArgb("#F3F6FB");

        _salesView.ItemsLayout = new LinearItemsLayout(ItemsLayoutOrientation.Vertical) { ItemSpacing = 9 };
        _salesView.ItemTemplate = new DataTemplate(() =>
        {
            var invoice = new Label { FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#172B4D") };
            invoice.SetBinding(Label.TextProperty, nameof(Sale.InvoiceNumber));

            var date = new Label { FontSize = 11, TextColor = Color.FromArgb("#64748B") };
            date.SetBinding(Label.TextProperty, new Binding(nameof(Sale.SoldAtLocal), stringFormat: "{0:yyyy/MM/dd  HH:mm}"));

            var method = new Label { FontSize = 11, TextColor = Color.FromArgb("#2457C5") };
            method.SetBinding(Label.TextProperty, nameof(Sale.PaymentMethodTitle));

            var amount = new Label { FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#087F70"), HorizontalTextAlignment = TextAlignment.End };
            amount.SetBinding(Label.TextProperty, new Binding(nameof(Sale.TotalAmount), converter: new MoneyConverter()));

            var open = new Button
            {
                Text = "مشاهده فاکتور",
                FontSize = 11,
                Padding = new Thickness(12, 7),
                CornerRadius = 9,
                BackgroundColor = Color.FromArgb("#E8F0FF"),
                TextColor = Color.FromArgb("#2457C5")
            };
            open.SetBinding(Button.CommandParameterProperty, new Binding("."));
            open.Clicked += async (_, e) =>
            {
                if (e is not null && open.CommandParameter is Sale sale)
                    await Navigation.PushAsync(new InvoicePage(_database, sale));
            };

            var details = new VerticalStackLayout { Spacing = 3, Children = { invoice, date, method } };
            var actions = new VerticalStackLayout
            {
                Spacing = 7,
                HorizontalOptions = LayoutOptions.End,
                Children = { amount, open }
            };
            var row = new Grid
            {
                ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
                ColumnSpacing = 12,
                FlowDirection = FlowDirection.LeftToRight,
                Children = { details, actions }
            };
            Grid.SetColumn(actions, 1);
            return new Border
            {
                Padding = new Thickness(14, 12),
                Background = new SolidColorBrush(Colors.White),
                Stroke = new SolidColorBrush(Color.FromArgb("#E2E8F0")),
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(15) },
                Content = row
            };
        });

        var heading = new VerticalStackLayout
        {
            Spacing = 3,
            Children =
            {
                new Label { Text = "لیست فروش", FontSize = 25, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#172B4D") },
                _countLabel
            }
        };
        Content = new Grid
        {
            Padding = 18,
            RowSpacing = 12,
            RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) },
            Children = { heading, _salesView }
        };
        Grid.SetRow(_salesView, 1);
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
            var sales = await _database.GetRecentSalesAsync(100);
            _salesView.ItemsSource = sales;
            _countLabel.Text = $"{sales.Count} فروش اخیر";
        }
        catch (Exception ex)
        {
            await DisplayAlert("لیست فروش", ex.Message, "باشه");
        }
    }


} فاکتور اخیر";
        }
        catch (Exception ex)
        {
            await DisplayAlert("لیست فروش", ex.Message, "باشه");
        }
    }
}
