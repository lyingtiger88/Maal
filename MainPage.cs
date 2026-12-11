using System.Collections.ObjectModel;
using Maal.Data;
using Maal.Models;
using Maal.Services;

namespace Maal;

public sealed class MainPage : ContentPage
{
    private readonly SubscriptionService _subscriptionService;
    private readonly ProductDatabase _database;
    private readonly ObservableCollection<Product> _products = new();

    private readonly VerticalStackLayout _layout;
    private readonly Label _subscriptionLabel;
    private readonly Label _productsHeader;
    private readonly Button _addButton;
    private readonly Button _refreshButton;
    private readonly Button _languageButton;
    private readonly CollectionView _productsView;

    private string _language = "fa";
    private bool _writeEnabled = true;
    private bool _expiryAlertShown;
    private bool _timerStarted;

    public bool IsWriteEnabled
    {
        get => _writeEnabled;
        private set
        {
            if (_writeEnabled == value)
                return;

            _writeEnabled = value;
            OnPropertyChanged();
        }
    }

    public MainPage(
        SubscriptionService subscriptionService,
        ProductDatabase database)
    {
        _subscriptionService = subscriptionService;
        _database = database;

        Title = "MAAL";
        BackgroundColor = Color.FromArgb("#F5F7FA");

        _subscriptionLabel = new Label
        {
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.DarkGreen
        };

        _productsHeader = new Label
        {
            FontSize = 20,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#172554")
        };

        _addButton = new Button
        {
            BackgroundColor = Color.FromArgb("#2457A7"),
            TextColor = Colors.White,
            CornerRadius = 10
        };
        _addButton.SetBinding(IsEnabledProperty,
            new Binding(nameof(IsWriteEnabled), source: this));
        _addButton.Clicked += AddProductClicked;

        _refreshButton = new Button
        {
            BackgroundColor = Color.FromArgb("#E2E8F0"),
            TextColor = Color.FromArgb("#172554"),
            CornerRadius = 10
        };
        _refreshButton.Clicked += RefreshClicked;

        _languageButton = new Button
        {
            Text = "English",
            BackgroundColor = Colors.White,
            TextColor = Color.FromArgb("#2457A7"),
            CornerRadius = 10
        };
        _languageButton.Clicked += ChangeLanguageClicked;

        _productsView = new CollectionView
        {
            ItemsSource = _products,
            SelectionMode = SelectionMode.None,
            EmptyView = new Label
            {
                Text = "هنوز کالایی ثبت نشده است.",
                HorizontalTextAlignment = TextAlignment.Center,
                TextColor = Colors.Gray,
                Margin = new Thickness(12)
            },
            ItemTemplate = CreateProductTemplate(),
            HeightRequest = 460
        };

        _layout = new VerticalStackLayout
        {
            Padding = new Thickness(24),
            Spacing = 14,
            Children =
            {
                new HorizontalStackLayout
                {
                    Spacing = 12,
                    Children =
                    {
                        new Label
                        {
                            Text = "MAAL",
                            FontSize = 30,
                            FontAttributes = FontAttributes.Bold,
                            TextColor = Color.FromArgb("#172554"),
                            VerticalOptions = LayoutOptions.Center
                        },
                        new Label
                        {
                            Text = "مدیریت فروشگاه",
                            FontSize = 14,
                            TextColor = Colors.Gray,
                            VerticalOptions = LayoutOptions.Center
                        }
                    }
                },
                _subscriptionLabel,
                new HorizontalStackLayout
                {
                    Spacing = 10,
                    Children = { _addButton, _refreshButton, _languageButton }
                },
                _productsHeader,
                _productsView
            }
        };

        Content = new ScrollView
        {
            Content = _layout
        };

        UpdateLanguage();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await RefreshPageAsync(showExpiryAlert: true);

        if (_timerStarted)
            return;

        _timerStarted = true;

        // Refresh often enough to switch to read-only close to the five-minute boundary.
        Dispatcher.StartTimer(TimeSpan.FromSeconds(5), () =>
        {
            _ = RefreshSubscriptionAsync(showExpiryAlert: true);
            return true;
        });
    }

    private DataTemplate CreateProductTemplate()
    {
        return new DataTemplate(() =>
        {
            var name = new Label
            {
                FontAttributes = FontAttributes.Bold,
                FontSize = 16,
                TextColor = Color.FromArgb("#172554"),
                VerticalOptions = LayoutOptions.Center
            };
            name.SetBinding(Label.TextProperty, nameof(Product.Name));

            var quantity = new Label
            {
                FontSize = 13,
                TextColor = Colors.Gray,
                VerticalOptions = LayoutOptions.Center
            };
            quantity.SetBinding(
                Label.TextProperty,
                new Binding(
                    nameof(Product.StockQuantity),
                    stringFormat: _language == "fa" ? "موجودی: {0}" : "Stock: {0}"));

            var deleteButton = new Button
            {
                Text = T("حذف", "Delete"),
                BackgroundColor = Color.FromArgb("#FEE2E2"),
                TextColor = Color.FromArgb("#991B1B"),
                CornerRadius = 8,
                Padding = new Thickness(12, 6)
            };
            deleteButton.SetBinding(
                Button.IsEnabledProperty,
                new Binding(nameof(IsWriteEnabled), source: this));
            deleteButton.Clicked += DeleteProductClicked;

            var details = new VerticalStackLayout
            {
                Spacing = 3,
                VerticalOptions = LayoutOptions.Center,
                Children = { name, quantity }
            };

            return new Border
            {
                Stroke = Color.FromArgb("#E2E8F0"),
                StrokeThickness = 1,
                BackgroundColor = Colors.White,
                Padding = new Thickness(12),
                Margin = new Thickness(0, 3),
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle
                {
                    CornerRadius = 10
                },
                Content = new Grid
                {
                    ColumnDefinitions =
                    {
                        new ColumnDefinition(GridLength.Star),
                        new ColumnDefinition(GridLength.Auto)
                    },
                    ColumnSpacing = 12,
                    Children =
                    {
                        details,
                        deleteButton
                    }
                }
            };
        });
    }

    private async Task RefreshPageAsync(bool showExpiryAlert)
    {
        await RefreshSubscriptionAsync(showExpiryAlert);
        await RefreshProductsAsync();
    }

    private async Task RefreshSubscriptionAsync(bool showExpiryAlert)
    {
        try
        {
            var status = await _subscriptionService.GetStatusAsync();
            IsWriteEnabled = status.CanWrite;

            if (!status.CanWrite)
            {
                _subscriptionLabel.Text = status.GetMessage(_language);
                _subscriptionLabel.TextColor = Color.FromArgb("#B91C1C");

                if (showExpiryAlert && !_expiryAlertShown)
                {
                    _expiryAlertShown = true;
                    await DisplayAlert("MAAL", status.GetMessage(_language), T("باشه", "OK"));
                }
            }
            else if (status.IsTestMode)
            {
                var remaining = status.Remaining;
                var clock = $"{(int)remaining.TotalMinutes:00}:{remaining.Seconds:00}";
                _subscriptionLabel.Text = T(
                    $"نسخه آزمایشی فعال است — زمان باقی‌مانده: {clock}",
                    $"Test mode active — time remaining: {clock}");
                _subscriptionLabel.TextColor = Color.FromArgb("#166534");
            }
            else
            {
                _subscriptionLabel.Text = T(
                    $"اشتراک فعال است — {status.Remaining.Days} روز باقی‌مانده",
                    $"Subscription active — {status.Remaining.Days} days remaining");
                _subscriptionLabel.TextColor = Color.FromArgb("#166534");
            }
        }
        catch (Exception ex)
        {
            IsWriteEnabled = false;
            _subscriptionLabel.Text = T(
                "بررسی اشتراک ناموفق بود؛ عملیات ثبت غیرفعال است.",
                "Subscription check failed; write operations are disabled.");
            _subscriptionLabel.TextColor = Color.FromArgb("#B91C1C");
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }

    private async Task RefreshProductsAsync()
    {
        try
        {
            var products = await _database.GetProductsAsync();
            _products.Clear();

            foreach (var product in products)
                _products.Add(product);
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "MAAL",
                T($"خطا در خواندن اطلاعات: {ex.Message}", $"Could not read data: {ex.Message}"),
                T("باشه", "OK"));
        }
    }

    private async void AddProductClicked(object? sender, EventArgs e)
    {
        try
        {
            var name = await DisplayPromptAsync(
                T("ثبت کالای جدید", "Add a product"),
                T("نام کالا را وارد کنید:", "Enter product name:"));

            if (string.IsNullOrWhiteSpace(name))
                return;

            var quantityText = await DisplayPromptAsync(
                T("موجودی کالا", "Product stock"),
                T("تعداد موجودی را وارد کنید:", "Enter stock quantity:"),
                keyboard: Keyboard.Numeric,
                initialValue: "0");

            if (!int.TryParse(quantityText, out var quantity) || quantity < 0)
            {
                await DisplayAlert("MAAL", T("تعداد واردشده معتبر نیست.", "Invalid quantity."), T("باشه", "OK"));
                return;
            }

            await _database.AddProductAsync(new Product
            {
                Name = name.Trim(),
                StockQuantity = quantity
            });

            await RefreshProductsAsync();
        }
        catch (SubscriptionWriteBlockedException ex)
        {
            IsWriteEnabled = false;
            await DisplayAlert("MAAL", ex.Status.GetMessage(_language), T("باشه", "OK"));
            await RefreshSubscriptionAsync(showExpiryAlert: false);
        }
        catch (Exception ex)
        {
            await DisplayAlert("MAAL", ex.Message, T("باشه", "OK"));
        }
    }

    private async void DeleteProductClicked(object? sender, EventArgs e)
    {
        if (sender is not Button button || button.BindingContext is not Product product)
            return;

        var confirmed = await DisplayAlert(
            "MAAL",
            T($"کالای «{product.Name}» حذف شود؟", $"Delete '{product.Name}'?"),
            T("حذف", "Delete"),
            T("انصراف", "Cancel"));

        if (!confirmed)
            return;

        try
        {
            await _database.DeleteProductAsync(product);
            await RefreshProductsAsync();
        }
        catch (SubscriptionWriteBlockedException ex)
        {
            IsWriteEnabled = false;
            await DisplayAlert("MAAL", ex.Status.GetMessage(_language), T("باشه", "OK"));
            await RefreshSubscriptionAsync(showExpiryAlert: false);
        }
        catch (Exception ex)
        {
            await DisplayAlert("MAAL", ex.Message, T("باشه", "OK"));
        }
    }

    private async void RefreshClicked(object? sender, EventArgs e)
    {
        await RefreshPageAsync(showExpiryAlert: true);
    }

    private async void ChangeLanguageClicked(object? sender, EventArgs e)
    {
        _language = _language == "fa" ? "en" : "fa";
        UpdateLanguage();
        _productsView.ItemTemplate = CreateProductTemplate();
        await RefreshSubscriptionAsync(showExpiryAlert: false);
    }

    private void UpdateLanguage()
    {
        FlowDirection = _language == "fa"
            ? FlowDirection.RightToLeft
            : FlowDirection.LeftToRight;

        _addButton.Text = T("ثبت کالای جدید", "Add product");
        _refreshButton.Text = T("بروزرسانی", "Refresh");
        _languageButton.Text = T("English", "فارسی");
        _productsHeader.Text = T("فهرست کالاها", "Products");
    }

    private string T(string persian, string english) =>
        _language == "fa" ? persian : english;
}
