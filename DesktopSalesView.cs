using Microsoft.Maui.Controls.Shapes;
using AdvancedShoppingApp.Models;
using AdvancedShoppingApp.Services;
using System.Globalization;

namespace AdvancedShoppingApp;

public sealed class DesktopSalesView : ContentView
{
    private readonly StoreDatabase _database;
    private readonly Page _host;
    private readonly Func<Page, Task> _navigate;
    private readonly List<CartLine> _cart = new();
    private List<Product> _allProducts = new();
    private List<Product> _products = new();
    private List<ProductCategory> _categories = new();
    private List<Customer> _customers = new();
    private List<CustomerQueueEntry> _queue = new();

    private readonly Entry _search = new()
    {
        Placeholder = "جستجوی محصول، نام یا بارکد...",
        ClearButtonVisibility = ClearButtonVisibility.WhileEditing,
        ReturnType = ReturnType.Search,
        HeightRequest = 46,
        FontSize = 14,
        TextColor = Color.FromArgb("#172B4D"),
        PlaceholderColor = Color.FromArgb("#94A3B8"),
        BackgroundColor = Colors.Transparent,
        FlowDirection = FlowDirection.RightToLeft
    };
    private readonly HorizontalStackLayout _queueHost = new() { Spacing = 9, FlowDirection = FlowDirection.RightToLeft };
    private readonly HorizontalStackLayout _categoryHost = new() { Spacing = 9, FlowDirection = FlowDirection.RightToLeft };
    private readonly CollectionView _productsView = new() { SelectionMode = SelectionMode.None, ItemSizingStrategy = ItemSizingStrategy.MeasureAllItems };
    private readonly CollectionView _cartView = new() { SelectionMode = SelectionMode.None, ItemSizingStrategy = ItemSizingStrategy.MeasureAllItems };
    private readonly GridItemsLayout _productLayout = new(3, ItemsLayoutOrientation.Vertical)
    {
        HorizontalItemSpacing = 9,
        VerticalItemSpacing = 9
    };
    private readonly Picker _customerPicker = new()
    {
        Title = "انتخاب مشتری (اختیاری)",
        TextColor = Color.FromArgb("#172B4D"),
        TitleColor = Color.FromArgb("#64748B"),
        BackgroundColor = Color.FromArgb("#F8FAFC")
    };
    private readonly Picker _paymentPicker = new()
    {
        Title = "روش پرداخت",
        TextColor = Color.FromArgb("#172B4D"),
        TitleColor = Color.FromArgb("#64748B"),
        BackgroundColor = Color.FromArgb("#F8FAFC"),
        SelectedIndex = 0
    };
    private readonly Label _productCount = new() { FontSize = 11, TextColor = Color.FromArgb("#64748B"), VerticalTextAlignment = TextAlignment.Center };
    private readonly Label _cartCount = new() { FontSize = 11, TextColor = Color.FromArgb("#64748B") };
    private readonly Label _activeCustomerLabel = new() { FontSize = 11, TextColor = Color.FromArgb("#64748B") };
    private readonly Label _subtotalLabel = new() { FontSize = 12, TextColor = Color.FromArgb("#334155") };
    private readonly Label _discountLabel = new() { FontSize = 12, TextColor = Color.FromArgb("#15803D") };
    private readonly Label _taxLabel = new() { FontSize = 12, TextColor = Color.FromArgb("#334155") };
    private readonly Label _totalLabel = new() { FontSize = 21, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#2457C5") };
    private readonly Button _discountButton = new()
    {
        Text = "اعمال تخفیف",
        FontSize = 11,
        Padding = new Thickness(10, 7),
        CornerRadius = 10,
        BackgroundColor = Color.FromArgb("#E8F0FF"),
        TextColor = Color.FromArgb("#2457C5")
    };
    private readonly Dictionary<string, Button> _orderTypeButtons = new();
    private int? _activeQueueEntryId;
    private Customer? _activeCustomer;
    private string _selectedCategory = "همه محصولات";
    private string _orderType = "InStore";
    private decimal _discount;
    private decimal _taxRate;
    private bool _syncingCustomerPicker;

    public DesktopSalesView(StoreDatabase database, Page host, Func<Page, Task> navigate)
    {
        _database = database;
        _host = host;
        _navigate = navigate;
        FlowDirection = FlowDirection.RightToLeft;
        BackgroundColor = Color.FromArgb("#F3F6FB");

        _paymentPicker.Items.Add("کارت‌خوان (پوز)");
        _paymentPicker.Items.Add("نقدی");
        _paymentPicker.Items.Add("نسیه");
        _paymentPicker.SelectedIndex = 0;

        _customerPicker.ItemDisplayBinding = new Binding(nameof(Customer.Name));
        _customerPicker.SelectedIndexChanged += OnCustomerChanged;
        _search.TextChanged += async (_, _) => await RefreshProductsAsync();
        _productsView.ItemsLayout = _productLayout;
        _productsView.ItemTemplate = CreateProductTemplate();
        _productsView.SizeChanged += (_, _) =>
        {
            var width = _productsView.Width;
            _productLayout.Span = width >= 980 ? 4 : width >= 650 ? 3 : 2;
        };
        _cartView.ItemsLayout = new LinearItemsLayout(ItemsLayoutOrientation.Vertical) { ItemSpacing = 7 };
        _cartView.ItemTemplate = CreateCartTemplate();
        _discountButton.Clicked += async (_, _) => await SetDiscountAsync();

        Content = BuildLayout();
    }

    public async Task RefreshAsync()
    {
        try
        {
            await _database.InitializeAsync();
            _categories = await _database.GetCategoriesAsync();
            _customers = await _database.GetCustomersAsync();
            _taxRate = ParseRate(await _database.GetSettingAsync("sales.taxRatePercent"));
            if (_activeCustomer is not null)
                _activeCustomer = _customers.FirstOrDefault(x => x.Id == _activeCustomer.Id);
            _syncingCustomerPicker = true;
            _customerPicker.ItemsSource = _customers;
            _customerPicker.SelectedItem = _activeCustomer;
            _syncingCustomerPicker = false;

            await RefreshQueueAsync();
            BuildCategories();
            await RefreshProductsAsync();
            UpdateCart();
        }
        catch (Exception ex)
        {
            await _host.DisplayAlert("بارگذاری داشبورد", ex.Message, "باشه");
        }
    }

    private View BuildLayout()
    {
        var root = new Grid
        {
            ColumnSpacing = 13,
            FlowDirection = FlowDirection.LeftToRight,
            ColumnDefinitions =
            {
                new ColumnDefinition(new GridLength(2.05, GridUnitType.Star)),
                new ColumnDefinition(new GridLength(1, GridUnitType.Star))
            }
        };

        var left = new Grid
        {
            RowSpacing = 11,
            FlowDirection = FlowDirection.RightToLeft,
            RowDefinitions =
            {
                new RowDefinition(new GridLength(130)),
                new RowDefinition(new GridLength(66)),
                new RowDefinition(new GridLength(112)),
                new RowDefinition(GridLength.Star)
            }
        };
        var queuePanel = BuildQueuePanel();
        left.Children.Add(queuePanel);
        Grid.SetRow(queuePanel, 0);
        var searchPanel = BuildSearchPanel();
        left.Children.Add(searchPanel);
        Grid.SetRow(searchPanel, 1);
        var categoriesPanel = BuildCategoriesPanel();
        left.Children.Add(categoriesPanel);
        Grid.SetRow(categoriesPanel, 2);
        var productsPanel = BuildProductsPanel();
        left.Children.Add(productsPanel);
        Grid.SetRow(productsPanel, 3);

        var cart = BuildCartPanel();
        root.Children.Add(left);
        Grid.SetColumn(left, 0);
        root.Children.Add(cart);
        Grid.SetColumn(cart, 1);
        return root;
    }

    private View BuildQueuePanel()
    {
        var heading = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            FlowDirection = FlowDirection.RightToLeft
        };
        var title = new Label
        {
            Text = "لیست مشتریان در صف",
            FontSize = 17,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#172B4D"),
            VerticalTextAlignment = TextAlignment.Center
        };
        var add = new Button
        {
            Text = "＋ افزودن مشتری",
            FontSize = 11,
            Padding = new Thickness(10, 6),
            CornerRadius = 9,
            HeightRequest = 34,
            BackgroundColor = Color.FromArgb("#E8F0FF"),
            TextColor = Color.FromArgb("#2457C5")
        };
        add.Clicked += async (_, _) => await AddCustomerToQueueAsync();
        heading.Children.Add(title);
        heading.Children.Add(add);
        Grid.SetColumn(add, 1);

        var scroll = new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
            HeightRequest = 76,
            Content = _queueHost
        };
        var body = new VerticalStackLayout { Spacing = 7, Children = { heading, scroll } };
        return Card(body, 12, 16);
    }

    private View BuildSearchPanel()
    {
        var scan = new Button
        {
            Text = "▥",
            FontSize = 22,
            WidthRequest = 52,
            HeightRequest = 46,
            Padding = 0,
            CornerRadius = 12,
            BackgroundColor = Color.FromArgb("#F8FAFC"),
            TextColor = Color.FromArgb("#2457C5"),
            BorderColor = Color.FromArgb("#E2E8F0"),
            BorderWidth = 1
        };
        scan.Clicked += (_, _) => _search.Focus();

        var searchBorder = new Border
        {
            Padding = new Thickness(12, 2),
            Background = new SolidColorBrush(Colors.White),
            Stroke = new SolidColorBrush(Color.FromArgb("#DDE5EF")),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(12) },
            Content = _search
        };
        var grid = new Grid
        {
            ColumnSpacing = 9,
            FlowDirection = FlowDirection.LeftToRight,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            Children = { scan, searchBorder }
        };
        Grid.SetColumn(searchBorder, 1);
        return Card(grid, 9, 15);
    }

    private View BuildCategoriesPanel()
    {
        var title = new Label
        {
            Text = "دسته‌بندی محصولات",
            FontSize = 16,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#172B4D")
        };
        var scroll = new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
            Content = _categoryHost
        };
        return Card(new VerticalStackLayout { Spacing = 9, Children = { title, scroll } }, 12, 16);
    }

    private View BuildProductsPanel()
    {
        var header = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            FlowDirection = FlowDirection.RightToLeft
        };
        header.Children.Add(new Label
        {
            Text = "محصولات",
            FontSize = 17,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#172B4D")
        });
        header.Children.Add(_productCount);
        Grid.SetColumn(_productCount, 1);

        _productsView.EmptyView = new VerticalStackLayout
        {
            Padding = new Thickness(20),
            Spacing = 7,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label { Text = "هنوز کالایی ثبت نشده است", FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#172B4D"), HorizontalTextAlignment = TextAlignment.Center },
                new Label { Text = "برای افزودن کالا از بخش «محصولات موجود» استفاده کنید.", FontSize = 12, TextColor = Color.FromArgb("#64748B"), HorizontalTextAlignment = TextAlignment.Center }
            }
        };

        var layout = new Grid
        {
            RowSpacing = 9,
            RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) },
            Children = { header, _productsView }
        };
        Grid.SetRow(_productsView, 1);
        return Card(layout, 12, 16);
    }

    private View BuildCartPanel()
    {
        var header = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            FlowDirection = FlowDirection.RightToLeft
        };
        var titleStack = new VerticalStackLayout
        {
            Spacing = 2,
            Children =
            {
                new Label { Text = "سبد خرید فعلی", FontSize = 19, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#172B4D") },
                _cartCount
            }
        };
        header.Children.Add(titleStack);
        var cartIcon = new Label { Text = "🛒", FontSize = 23, TextColor = Color.FromArgb("#2457C5"), VerticalTextAlignment = TextAlignment.Center };
        header.Children.Add(cartIcon);
        Grid.SetColumn(cartIcon, 1);

        var orderTypes = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            },
            ColumnSpacing = 5,
            FlowDirection = FlowDirection.RightToLeft
        };
        var inStoreButton = CreateOrderTypeButton("حضوری", "InStore");
        orderTypes.Children.Add(inStoreButton);
        var takeawayButton = CreateOrderTypeButton("بیرون‌بر", "Takeaway");
        orderTypes.Children.Add(takeawayButton);
        Grid.SetColumn(takeawayButton, 1);
        var deliveryButton = CreateOrderTypeButton("ارسال", "Delivery");
        orderTypes.Children.Add(deliveryButton);
        Grid.SetColumn(deliveryButton, 2);

        var customerPanel = new VerticalStackLayout
        {
            Spacing = 4,
            Children =
            {
                new Label { Text = "مشتری سفارش", FontSize = 11, TextColor = Color.FromArgb("#64748B") },
                _customerPicker,
                _activeCustomerLabel
            }
        };

        _cartView.EmptyView = new VerticalStackLayout
        {
            Padding = new Thickness(12, 24),
            Spacing = 7,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label { Text = "سبد خرید خالی است", FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#475569"), HorizontalTextAlignment = TextAlignment.Center },
                new Label { Text = "برای افزودن کالا، روی دکمه + محصولات بزنید.", FontSize = 11, TextColor = Color.FromArgb("#94A3B8"), HorizontalTextAlignment = TextAlignment.Center }
            }
        };

        var paymentAndDiscount = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            ColumnSpacing = 8,
            FlowDirection = FlowDirection.RightToLeft,
            Children = { _paymentPicker, _discountButton }
        };
        Grid.SetColumn(_discountButton, 1);

        var summary = new VerticalStackLayout
        {
            Spacing = 7,
            Children =
            {
                SummaryRow("جمع جزء", _subtotalLabel),
                SummaryRow("تخفیف", _discountLabel),
                SummaryRow("مالیات", _taxLabel),
                BuildTotalRow()
            }
        };

        var checkout = new Button
        {
            Text = "ثبت و پرداخت  (F9)",
            FontSize = 16,
            FontAttributes = FontAttributes.Bold,
            HeightRequest = 54,
            CornerRadius = 13,
            BackgroundColor = Color.FromArgb("#078CA7"),
            TextColor = Colors.White
        };
        checkout.Clicked += async (_, _) => await CheckoutAsync();

        var panel = new Grid
        {
            Padding = 14,
            RowSpacing = 9,
            FlowDirection = FlowDirection.RightToLeft,
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto)
            },
            Children = { header, orderTypes, customerPanel, _cartView, paymentAndDiscount, summary, checkout }
        };
        Grid.SetRow(orderTypes, 1);
        Grid.SetRow(customerPanel, 2);
        Grid.SetRow(_cartView, 3);
        Grid.SetRow(paymentAndDiscount, 4);
        Grid.SetRow(summary, 5);
        Grid.SetRow(checkout, 6);
        return Card(panel, 0, 18);
    }

    private Button CreateOrderTypeButton(string title, string key)
    {
        var button = new Button
        {
            Text = title,
            FontSize = 11,
            Padding = new Thickness(6, 8),
            CornerRadius = 10,
            HeightRequest = 38
        };
        button.Clicked += (_, _) =>
        {
            _orderType = key;
            UpdateOrderTypeButtons();
        };
        _orderTypeButtons[key] = button;
        UpdateOrderTypeButtons();
        return button;
    }

    private void UpdateOrderTypeButtons()
    {
        foreach (var item in _orderTypeButtons)
        {
            var selected = item.Key == _orderType;
            item.Value.BackgroundColor = selected ? Color.FromArgb("#E8F0FF") : Color.FromArgb("#F8FAFC");
            item.Value.TextColor = selected ? Color.FromArgb("#2457C5") : Color.FromArgb("#475569");
            item.Value.BorderColor = selected ? Color.FromArgb("#9DBBFF") : Color.FromArgb("#E2E8F0");
            item.Value.BorderWidth = 1;
        }
    }

    private static View SummaryRow(string title, Label value)
    {
        var row = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            FlowDirection = FlowDirection.RightToLeft
        };
        row.Children.Add(new Label { Text = title, FontSize = 12, TextColor = Color.FromArgb("#475569"), VerticalTextAlignment = TextAlignment.Center });
        row.Children.Add(value);
        Grid.SetColumn(value, 1);
        return row;
    }

    private View BuildTotalRow()
    {
        var row = new Grid
        {
            Padding = new Thickness(12, 10),
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            FlowDirection = FlowDirection.RightToLeft
        };
        row.Children.Add(new Label { Text = "مبلغ نهایی", FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#172B4D"), VerticalTextAlignment = TextAlignment.Center });
        row.Children.Add(_totalLabel);
        Grid.SetColumn(_totalLabel, 1);
        return new Border
        {
            Background = new SolidColorBrush(Color.FromArgb("#EAF2FF")),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(13) },
            Content = row
        };
    }

    private DataTemplate CreateProductTemplate()
    {
        return new DataTemplate(() =>
        {
            var image = new Image { Aspect = Aspect.AspectFill };
            image.SetBinding(Image.SourceProperty, nameof(Product.ImageSourcePath));
            image.SetBinding(VisualElement.IsVisibleProperty, nameof(Product.HasImage));

            var glyph = new Label
            {
                FontSize = 29,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            };
            glyph.SetBinding(Label.TextProperty, nameof(Product.IconGlyph));
            glyph.SetBinding(VisualElement.IsVisibleProperty, nameof(Product.HasNoImage));

            var imageGrid = new Grid { WidthRequest = 70, HeightRequest = 70, Children = { image, glyph } };
            var imageBorder = new Border
            {
                WidthRequest = 70,
                HeightRequest = 70,
                Background = new SolidColorBrush(Color.FromArgb("#F1F5F9")),
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(11) },
                Content = imageGrid
            };

            var name = new Label
            {
                FontSize = 13,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#172B4D"),
                LineBreakMode = LineBreakMode.TailTruncation,
                MaxLines = 2
            };
            name.SetBinding(Label.TextProperty, nameof(Product.Name));
            var sku = new Label { FontSize = 10, TextColor = Color.FromArgb("#94A3B8") };
            sku.SetBinding(Label.TextProperty, new Binding(nameof(Product.Sku), stringFormat: "کد: {0}"));
            var price = new Label { FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#087F70") };
            price.SetBinding(Label.TextProperty, new Binding(nameof(Product.SellingPrice), converter: new MoneyConverter()));
            var stock = new Label { FontSize = 10, TextColor = Color.FromArgb("#64748B") };
            stock.SetBinding(Label.TextProperty, new Binding(nameof(Product.StockQuantity), stringFormat: "موجودی: {0}"));

            var details = new VerticalStackLayout
            {
                Spacing = 3,
                VerticalOptions = LayoutOptions.Center,
                Children = { name, sku, price, stock }
            };

            var add = new Button
            {
                Text = "＋",
                FontSize = 22,
                WidthRequest = 38,
                HeightRequest = 38,
                Padding = 0,
                CornerRadius = 10,
                BackgroundColor = Color.FromArgb("#F0F5FF"),
                TextColor = Color.FromArgb("#2457C5"),
                BorderColor = Color.FromArgb("#BFD1FF"),
                BorderWidth = 1,
                VerticalOptions = LayoutOptions.Center
            };
            add.SetBinding(Button.CommandParameterProperty, new Binding("."));
            add.Clicked += OnProductAddClicked;

            var row = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                },
                ColumnSpacing = 8,
                FlowDirection = FlowDirection.RightToLeft,
                Children = { imageBorder, details, add }
            };
            Grid.SetColumn(details, 1);
            Grid.SetColumn(add, 2);

            return new Border
            {
                Padding = new Thickness(9, 8),
                Background = new SolidColorBrush(Colors.White),
                Stroke = new SolidColorBrush(Color.FromArgb("#E2E8F0")),
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(14) },
                Content = row
            };
        });
    }

    private DataTemplate CreateCartTemplate()
    {
        return new DataTemplate(() =>
        {
            var image = new Image { Aspect = Aspect.AspectFill };
            image.SetBinding(Image.SourceProperty, nameof(CartLine.ImageSourcePath));
            image.SetBinding(VisualElement.IsVisibleProperty, nameof(CartLine.HasImage));
            var fallback = new Label
            {
                Text = "📦",
                FontSize = 22,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            };
            fallback.SetBinding(VisualElement.IsVisibleProperty, new Binding(nameof(CartLine.HasImage), converter: new InverseBooleanConverter()));
            var imageBox = new Border
            {
                WidthRequest = 46,
                HeightRequest = 46,
                Background = new SolidColorBrush(Color.FromArgb("#F1F5F9")),
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(9) },
                Content = new Grid { Children = { image, fallback } }
            };

            var name = new Label { FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#172B4D"), LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 2 };
            name.SetBinding(Label.TextProperty, nameof(CartLine.Name));
            var unit = new Label { FontSize = 10, TextColor = Color.FromArgb("#64748B") };
            unit.SetBinding(Label.TextProperty, new Binding(nameof(CartLine.UnitPrice), converter: new MoneyConverter(), stringFormat: "هر واحد: {0}"));
            var lineTotal = new Label { FontSize = 11, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#087F70") };
            lineTotal.SetBinding(Label.TextProperty, new Binding(nameof(CartLine.Total), converter: new MoneyConverter()));
            var detail = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { name, unit, lineTotal } };

            Button QuantityButton(string text, EventHandler handler, string color)
            {
                var button = new Button
                {
                    Text = text,
                    FontSize = 13,
                    WidthRequest = 29,
                    HeightRequest = 29,
                    Padding = 0,
                    CornerRadius = 8,
                    BackgroundColor = Color.FromArgb("#F8FAFC"),
                    TextColor = Color.FromArgb(color),
                    BorderColor = Color.FromArgb("#E2E8F0"),
                    BorderWidth = 1
                };
                button.SetBinding(Button.CommandParameterProperty, new Binding("."));
                button.Clicked += handler;
                return button;
            }

            var quantity = new Label { FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#172B4D"), VerticalTextAlignment = TextAlignment.Center, MinimumWidthRequest = 17, HorizontalTextAlignment = TextAlignment.Center };
            quantity.SetBinding(Label.TextProperty, new Binding(nameof(CartLine.Quantity)));
            var controls = new HorizontalStackLayout
            {
                Spacing = 3,
                VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    QuantityButton("−", OnCartDecreaseClicked, "#475569"),
                    quantity,
                    QuantityButton("＋", OnCartIncreaseClicked, "#2457C5"),
                    QuantityButton("×", OnCartRemoveClicked, "#DC2626")
                }
            };

            var row = new Grid
            {
                ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
                ColumnSpacing = 7,
                FlowDirection = FlowDirection.RightToLeft,
                Children = { imageBox, detail, controls }
            };
            Grid.SetColumn(detail, 1);
            Grid.SetColumn(controls, 2);

            return new Border
            {
                Padding = new Thickness(7),
                Background = new SolidColorBrush(Colors.White),
                Stroke = new SolidColorBrush(Color.FromArgb("#E8EDF4")),
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(11) },
                Content = row
            };
        });
    }

    private static Border Card(View content, double padding, double radius)
    {
        return new Border
        {
            Padding = new Thickness(padding),
            Background = new SolidColorBrush(Colors.White),
            Stroke = new SolidColorBrush(Color.FromArgb("#E1E7F0")),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(radius) },
            Content = content
        };
    }

    private void BuildCategories()
    {
        _categoryHost.Children.Clear();
        AddCategoryButton("همه محصولات");
        foreach (var category in _categories)
            AddCategoryButton(category.Name);
    }

    private void AddCategoryButton(string title)
    {
        var selected = title == _selectedCategory;
        var button = new Button
        {
            Text = title,
            FontSize = 11,
            Padding = new Thickness(13, 9),
            HeightRequest = 42,
            CornerRadius = 11,
            BackgroundColor = selected ? Color.FromArgb("#E8F0FF") : Color.FromArgb("#F8FAFC"),
            TextColor = selected ? Color.FromArgb("#2457C5") : Color.FromArgb("#334155"),
            BorderColor = selected ? Color.FromArgb("#9DBBFF") : Color.FromArgb("#E2E8F0"),
            BorderWidth = 1
        };
        button.Clicked += async (_, _) =>
        {
            _selectedCategory = title;
            BuildCategories();
            await RefreshProductsAsync();
        };
        _categoryHost.Children.Add(button);
    }

    private async Task RefreshProductsAsync()
    {
        try
        {
            _allProducts = await _database.GetProductsAsync();
            var term = _search.Text?.Trim() ?? string.Empty;
            var matching = term.Length == 0
                ? _allProducts
                : _allProducts.Where(p =>
                    p.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    p.Sku.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    p.Barcode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    p.QrCode.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
            _products = _selectedCategory == "همه محصولات"
                ? matching
                : matching.Where(x => x.Category == _selectedCategory).ToList();
            _productsView.ItemsSource = _products;
            _productCount.Text = $"{ToPersianDigits(_products.Count.ToString(CultureInfo.InvariantCulture))} کالا";
        }
        catch (Exception ex)
        {
            await _host.DisplayAlert("جستجوی کالا", ex.Message, "باشه");
        }
    }

    private async Task RefreshQueueAsync()
    {
        _queue = await _database.GetCustomerQueueAsync();
        var active = _queue.FirstOrDefault(x => x.IsInProgress);
        _activeQueueEntryId = active?.Id;
        if (active is not null)
            _activeCustomer = _customers.FirstOrDefault(x => x.Id == active.CustomerId);
        else if (_activeQueueEntryId is null && _activeCustomer is not null)
            _activeCustomer = _customers.FirstOrDefault(x => x.Id == _activeCustomer.Id);

        _syncingCustomerPicker = true;
        _customerPicker.SelectedItem = _activeCustomer;
        _syncingCustomerPicker = false;
        _activeCustomerLabel.Text = _activeCustomer is null ? "مشتری انتخاب نشده است" : $"مشتری فعال: {_activeCustomer.Name}";

        _queueHost.Children.Clear();
        if (_queue.Count == 0)
        {
            _queueHost.Children.Add(new Border
            {
                WidthRequest = 230,
                Padding = new Thickness(12, 8),
                Background = new SolidColorBrush(Color.FromArgb("#F8FAFC")),
                Stroke = new SolidColorBrush(Color.FromArgb("#E2E8F0")),
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(12) },
                Content = new Label { Text = "هنوز مشتری در صف ثبت نشده است.", FontSize = 11, TextColor = Color.FromArgb("#64748B"), VerticalTextAlignment = TextAlignment.Center }
            });
            return;
        }

        foreach (var entry in _queue)
        {
            var selected = entry.IsInProgress;
            var statusText = selected ? "در حال خرید" : "در انتظار";
            var statusColor = selected ? "#15803D" : "#D97706";
            var statusBackground = selected ? "#DCFCE7" : "#FFF1DB";
            var card = new Border
            {
                WidthRequest = 166,
                Padding = new Thickness(10, 7),
                Background = new SolidColorBrush(selected ? Color.FromArgb("#F5F9FF") : Colors.White),
                Stroke = new SolidColorBrush(Color.FromArgb(selected ? "#75A5FF" : "#E2E8F0")),
                StrokeThickness = selected ? 1.5 : 1,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(12) },
                Content = new VerticalStackLayout
                {
                    Spacing = 3,
                    Children =
                    {
                        new Label { Text = entry.CustomerName, FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#172B4D"), LineBreakMode = LineBreakMode.TailTruncation },
                        new Label { Text = $"شماره صف: {entry.QueueNumber}", FontSize = 10, TextColor = Color.FromArgb("#64748B") },
                        new Border
                        {
                            Padding = new Thickness(7, 3),
                            HorizontalOptions = LayoutOptions.Start,
                            Background = new SolidColorBrush(Color.FromArgb(statusBackground)),
                            StrokeThickness = 0,
                            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(8) },
                            Content = new Label { Text = statusText, FontSize = 10, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(statusColor) }
                        }
                    }
                }
            };
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await ActivateQueueCustomerAsync(entry);
            card.GestureRecognizers.Add(tap);
            _queueHost.Children.Add(card);
        }
    }

    private async Task AddCustomerToQueueAsync()
    {
        try
        {
            if (_customers.Count == 0)
            {
                await _host.DisplayAlert("صف مشتریان", "ابتدا مشتری را در بخش مدیریت مشتریان ثبت کنید.", "باشه");
                await _navigate(new DesktopCustomersPage(_database));
                return;
            }

            var choices = _customers.Select(x => string.IsNullOrWhiteSpace(x.Phone) ? x.Name : $"{x.Name} • {x.Phone}").ToArray();
            var selected = await _host.DisplayActionSheet("انتخاب مشتری برای افزودن به صف", "انصراف", null, choices);
            var index = Array.IndexOf(choices, selected);
            if (index < 0) return;

            await _database.AddCustomerToQueueAsync(_customers[index].Id);
            await RefreshQueueAsync();
        }
        catch (Exception ex)
        {
            await _host.DisplayAlert("صف مشتریان", ex.Message, "باشه");
        }
    }

    private async Task ActivateQueueCustomerAsync(CustomerQueueEntry entry)
    {
        try
        {
            await _database.SetQueueCustomerActiveAsync(entry.Id);
            _activeQueueEntryId = entry.Id;
            _activeCustomer = _customers.FirstOrDefault(x => x.Id == entry.CustomerId);
            _syncingCustomerPicker = true;
            _customerPicker.SelectedItem = _activeCustomer;
            _syncingCustomerPicker = false;
            await RefreshQueueAsync();
        }
        catch (Exception ex)
        {
            await _host.DisplayAlert("انتخاب مشتری", ex.Message, "باشه");
        }
    }

    private void OnCustomerChanged(object? sender, EventArgs e)
    {
        if (_syncingCustomerPicker) return;
        _activeCustomer = _customerPicker.SelectedItem as Customer;
        _activeQueueEntryId = _queue.FirstOrDefault(x => x.IsInProgress && x.CustomerId == _activeCustomer?.Id)?.Id;
        _activeCustomerLabel.Text = _activeCustomer is null ? "مشتری انتخاب نشده است" : $"مشتری فعال: {_activeCustomer.Name}";
    }

    private async void OnProductAddClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: Product product })
            await AddProductAsync(product);
    }

    private async Task AddProductAsync(Product product)
    {
        var current = _cart.FirstOrDefault(x => x.ProductId == product.Id);
        var latest = _allProducts.FirstOrDefault(x => x.Id == product.Id) ?? product;
        if (latest.StockQuantity <= 0)
        {
            await _host.DisplayAlert("موجودی کالا", $"موجودی «{product.Name}» تمام شده است.", "باشه");
            return;
        }
        if (current is not null)
        {
            if (current.Quantity >= latest.StockQuantity)
            {
                await _host.DisplayAlert("موجودی ناکافی", $"فقط {latest.StockQuantity} عدد از این کالا موجود است.", "باشه");
                return;
            }
            current.Quantity++;
        }
        else
        {
            _cart.Add(new CartLine
            {
                ProductId = product.Id,
                Name = product.Name,
                Quantity = 1,
                UnitPrice = product.SellingPrice,
                ImageFileName = product.ImageFileName
            });
        }
        UpdateCart();
    }

    private void OnCartIncreaseClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: CartLine line }) return;
        var product = _allProducts.FirstOrDefault(x => x.Id == line.ProductId);
        if (product is null || line.Quantity >= product.StockQuantity)
        {
            _ = _host.DisplayAlert("موجودی ناکافی", "تعداد درخواستی از موجودی انبار بیشتر است.", "باشه");
            return;
        }
        line.Quantity++;
        UpdateCart();
    }

    private void OnCartDecreaseClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: CartLine line }) return;
        if (line.Quantity <= 1)
            _cart.Remove(line);
        else
            line.Quantity--;
        UpdateCart();
    }

    private void OnCartRemoveClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: CartLine line })
        {
            _cart.Remove(line);
            UpdateCart();
        }
    }

    private void UpdateCart()
    {
        _cartView.ItemsSource = null;
        _cartView.ItemsSource = _cart.ToList();
        var quantity = _cart.Sum(x => x.Quantity);
        var subtotal = _cart.Sum(x => x.Total);
        if (_discount > subtotal) _discount = subtotal;
        _cartCount.Text = $"{ToPersianDigits(quantity.ToString(CultureInfo.InvariantCulture))} قلم";
        _discountButton.Text = _discount == 0 ? "اعمال تخفیف" : $"تخفیف: {Money.Format(_discount)}";
        UpdateSummary();
    }

    private void UpdateSummary()
    {
        var subtotal = _cart.Sum(x => x.Total);
        var discount = Math.Min(_discount, subtotal);
        var taxable = subtotal - discount;
        var tax = decimal.Round(taxable * _taxRate / 100m, 0, MidpointRounding.AwayFromZero);
        var total = taxable + tax;
        _subtotalLabel.Text = Money.Format(subtotal);
        _discountLabel.Text = discount == 0 ? Money.Format(0) : "− " + Money.Format(discount);
        _taxLabel.Text = $"{Money.Format(tax)}  ({ToPersianDigits(_taxRate.ToString("0.#", CultureInfo.InvariantCulture))}٪)";
        _totalLabel.Text = Money.Format(total);
    }

    private async Task SetDiscountAsync()
    {
        var initial = Money.Number(_discount);
        var value = await _host.DisplayPromptAsync(
            "تخفیف فاکتور",
            $"مبلغ تخفیف را به {Money.Unit} وارد کنید. برای حذف تخفیف عدد صفر را بنویسید.",
            "اعمال",
            "انصراف",
            initialValue: initial,
            keyboard: Keyboard.Numeric);
        if (value is null) return;
        try
        {
            var amount = Money.ParseInput(value);
            var subtotal = _cart.Sum(x => x.Total);
            if (amount < 0 || amount > subtotal)
                throw new InvalidOperationException("تخفیف باید بین صفر و جمع جزء فاکتور باشد.");
            _discount = amount;
            UpdateCart();
        }
        catch (Exception ex)
        {
            await _host.DisplayAlert("مبلغ تخفیف", ex.Message, "باشه");
        }
    }

    private async Task CheckoutAsync()
    {
        if (_cart.Count == 0)
        {
            await _host.DisplayAlert("سبد خرید خالی است", "ابتدا کالا به سبد خرید اضافه کنید.", "باشه");
            return;
        }

        var paymentMethod = _paymentPicker.SelectedIndex switch
        {
            0 => "POS",
            1 => "Cash",
            2 => "Credit",
            _ => ""
        };
        if (string.IsNullOrWhiteSpace(paymentMethod))
        {
            await _host.DisplayAlert("روش پرداخت", "روش پرداخت را انتخاب کنید.", "باشه");
            return;
        }

        var customer = _activeCustomer ?? _customerPicker.SelectedItem as Customer;
        if (paymentMethod == "Credit" && customer is null)
        {
            await _host.DisplayAlert("انتخاب مشتری", "برای ثبت فروش نسیه، یک مشتری انتخاب کنید.", "باشه");
            return;
        }

        var subtotal = _cart.Sum(x => x.Total);
        var tax = decimal.Round((subtotal - _discount) * _taxRate / 100m, 0, MidpointRounding.AwayFromZero);
        var total = subtotal - _discount + tax;
        var confirmed = await _host.DisplayAlert(
            "تأیید ثبت فاکتور",
            $"تعداد اقلام: {ToPersianDigits(_cart.Sum(x => x.Quantity).ToString())}\nمبلغ نهایی: {Money.Format(total)}\nروش پرداخت: {_paymentPicker.SelectedItem}",
            "ثبت فاکتور",
            "بازگشت");
        if (!confirmed) return;

        try
        {
            var sale = await _database.CompleteCartAsync(
                _cart.ToList(),
                paymentMethod,
                customer?.Id,
                _discount,
                _taxRate,
                _orderType);

            if (_activeQueueEntryId.HasValue)
                await _database.CompleteQueueCustomerAsync(_activeQueueEntryId.Value);

            _cart.Clear();
            _discount = 0;
            _activeQueueEntryId = null;
            _activeCustomer = null;
            _syncingCustomerPicker = true;
            _customerPicker.SelectedItem = null;
            _syncingCustomerPicker = false;
            await RefreshAsync();
            await _navigate(new InvoicePage(_database, sale));
        }
        catch (Exception ex)
        {
            await _host.DisplayAlert("ثبت فاکتور ناموفق بود", ex.Message, "باشه");
        }
    }

    private static decimal ParseRate(string? value)
    {
        var normalized = NormalizeDigits(value);
        return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out var rate)
            ? Math.Clamp(rate, 0m, 100m)
            : 0m;
    }

    private static string NormalizeDigits(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var result = value.Trim()
            .Replace('۰', '0').Replace('۱', '1').Replace('۲', '2').Replace('۳', '3')
            .Replace('۴', '4').Replace('۵', '5').Replace('۶', '6').Replace('۷', '7')
            .Replace('۸', '8').Replace('۹', '9')
            .Replace('٬', ',').Replace('٫', '.');
        return result;
    }

    private static string ToPersianDigits(string value) =>
        value.Replace('0', '۰').Replace('1', '۱').Replace('2', '۲').Replace('3', '۳')
             .Replace('4', '۴').Replace('5', '۵').Replace('6', '۶').Replace('7', '۷')
             .Replace('8', '۸').Replace('9', '۹');

    private sealed class InverseBooleanConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => value is bool flag && !flag;
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => value is bool flag && !flag;
    }
}
