using AdvancedShoppingApp.Models;
using AdvancedShoppingApp.Services;
using Microsoft.Maui.Controls.Shapes;

namespace AdvancedShoppingApp;

/// <summary>
/// Windows-only customer and account workspace. The Android CustomersPage remains unchanged.
/// </summary>
public sealed class DesktopCustomersPage : ContentPage
{
    private readonly StoreDatabase _db;

    private readonly Entry _firstName = MakeEntry("مثلاً رضا");
    private readonly Entry _lastName = MakeEntry("مثلاً احمدی");
    private readonly Entry _phone = MakeEntry("0912 345 6789", Keyboard.Telephone);
    private readonly Entry _address = MakeEntry("شهر، خیابان، پلاک و واحد");
    private readonly Editor _notes = new()
    {
        Placeholder = "توضیحات تکمیلی مشتری",
        FontSize = 12,
        TextColor = Color.FromArgb("#18243A"),
        PlaceholderColor = Color.FromArgb("#98A4B7"),
        BackgroundColor = Colors.Transparent,
        HeightRequest = 66,
        AutoSize = EditorAutoSizeOption.Disabled,
        FlowDirection = FlowDirection.RightToLeft
    };

    private readonly SearchBar _search = new()
    {
        Placeholder = "جستجو با نام یا شماره تماس...",
        FontSize = 12,
        HeightRequest = 43,
        BackgroundColor = Colors.Transparent,
        TextColor = Color.FromArgb("#18243A"),
        PlaceholderColor = Color.FromArgb("#98A4B7"),
        FlowDirection = FlowDirection.RightToLeft
    };

    private readonly Entry _amount = MakeEntry("مثلاً ۲۵,۰۰۰,۰۰۰", Keyboard.Numeric);
    private readonly Entry _description = MakeEntry("مثلاً خرید کالا یا شرح پرداخت");
    private readonly DatePicker _entryDate = new()
    {
        Date = DateTime.Today,
        Format = "yyyy/MM/dd",
        FontSize = 12,
        HeightRequest = 42,
        TextColor = Color.FromArgb("#18243A"),
        BackgroundColor = Colors.Transparent,
        FlowDirection = FlowDirection.RightToLeft
    };

    private readonly VerticalStackLayout _customerRows = new() { Spacing = 7 };
    private readonly VerticalStackLayout _recentInvoices = new() { Spacing = 7 };
    private readonly VerticalStackLayout _ledgerRows = new() { Spacing = 6 };

    private readonly Label _customerCount = new()
    {
        FontSize = 11,
        FontAttributes = FontAttributes.Bold,
        TextColor = Color.FromArgb("#34415B")
    };
    private readonly Label _selectedName = new()
    {
        FontSize = 16,
        FontAttributes = FontAttributes.Bold,
        TextColor = Color.FromArgb("#17233A")
    };
    private readonly Label _selectedPhone = new()
    {
        FontSize = 11,
        TextColor = Color.FromArgb("#8793A8")
    };
    private readonly Label _selectedInitial = new()
    {
        FontSize = 18,
        FontAttributes = FontAttributes.Bold,
        TextColor = Colors.White,
        HorizontalTextAlignment = TextAlignment.Center,
        VerticalTextAlignment = TextAlignment.Center
    };
    private readonly Label _balanceCaption = new()
    {
        Text = "مانده حساب",
        FontSize = 10,
        TextColor = Color.FromArgb("#B91C1C"),
        HorizontalTextAlignment = TextAlignment.Center
    };
    private readonly Label _balanceValue = new()
    {
        Text = "مشتری انتخاب نشده",
        FontSize = 14,
        FontAttributes = FontAttributes.Bold,
        TextColor = Color.FromArgb("#B91C1C"),
        HorizontalTextAlignment = TextAlignment.Center
    };
    private readonly Label _invoiceCount = new()
    {
        FontSize = 11,
        TextColor = Color.FromArgb("#7A879B")
    };
    private readonly Label _ledgerHeading = new()
    {
        Text = "گردش حساب",
        FontSize = 15,
        FontAttributes = FontAttributes.Bold,
        TextColor = Color.FromArgb("#17233A")
    };

    private readonly Border _balanceCard = new()
    {
        Padding = new Thickness(14, 10),
        Background = new SolidColorBrush(Color.FromArgb("#FFF0F1")),
        Stroke = new SolidColorBrush(Color.FromArgb("#FFE0E4")),
        StrokeThickness = 1,
        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(12) }
    };

    private readonly Button _saveCustomerButton = ActionButton("ذخیره اطلاعات مشتری  ✓", "#5038ED", Colors.White);
    private readonly Button _editSelectedButton = SmallButton("ویرایش مشتری", "#EEF0FF", "#4F3BE8");
    private readonly Button _invoiceModeButton = SmallButton("ثبت فاکتور", "#5038ED", "#FFFFFF");
    private readonly Button _paymentModeButton = SmallButton("ثبت پرداخت", "#F1F4F9", "#64748B");
    private readonly Button _cashButton = SmallButton("خرید نقدی", "#FFFFFF", "#64748B");
    private readonly Button _creditButton = SmallButton("خرید نسیه (بدهکار)", "#FFFFFF", "#64748B");
    private readonly Button _submitEntryButton = ActionButton("ثبت فاکتور جدید  ＋", "#5038ED", Colors.White);

    private readonly Border _selectedCustomerCard = new()
    {
        Padding = new Thickness(12, 10),
        Background = new SolidColorBrush(Color.FromArgb("#F2F4FF")),
        Stroke = new SolidColorBrush(Color.FromArgb("#E1E5FF")),
        StrokeThickness = 1,
        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(13) }
    };

    private readonly VerticalStackLayout _invoiceTypePanel = new() { Spacing = 7 };
    private readonly Grid _bodyGrid = new() { ColumnSpacing = 18, RowSpacing = 14, FlowDirection = FlowDirection.LeftToRight };

    private readonly View _leftColumn;
    private readonly View _rightColumn;

    private List<Customer> _customers = new();
    private List<CustomerLedgerEntry> _allLedgerEntries = new();
    private Dictionary<int, List<CustomerLedgerEntry>> _ledgerByCustomer = new();
    private Dictionary<int, decimal> _balances = new();
    private Customer? _selectedCustomer;
    private int _editingCustomerId;
    private string _entryMode = "Invoice";
    private string _invoicePaymentMethod = "Cash";
    private bool? _lastWideLayout;

    public DesktopCustomersPage(StoreDatabase database)
    {
        _db = database;
        Title = "مشتریان و حساب‌ها";
        FlowDirection = FlowDirection.RightToLeft;
        BackgroundColor = Color.FromArgb("#F4F6FC");

        _leftColumn = BuildLeftColumn();
        _rightColumn = BuildRightColumn();

        _search.TextChanged += (_, _) => RenderCustomerRows();
        _saveCustomerButton.Clicked += async (_, _) => await SaveCustomerAsync();
        _editSelectedButton.Clicked += (_, _) => BeginEditSelectedCustomer();
        _invoiceModeButton.Clicked += (_, _) => SetEntryMode("Invoice");
        _paymentModeButton.Clicked += (_, _) => SetEntryMode("Payment");
        _cashButton.Clicked += (_, _) => SetInvoicePaymentMethod("Cash");
        _creditButton.Clicked += (_, _) => SetInvoicePaymentMethod("Credit");
        _submitEntryButton.Clicked += async (_, _) => await SubmitAccountEntryAsync();

        var header = BuildHeader();
        var pageContent = new VerticalStackLayout
        {
            Padding = new Thickness(22, 17, 22, 20),
            Spacing = 15,
            Children = { header, _bodyGrid }
        };

        Content = new ScrollView
        {
            Orientation = ScrollOrientation.Vertical,
            VerticalScrollBarVisibility = ScrollBarVisibility.Default,
            Content = pageContent
        };

        _bodyGrid.SizeChanged += (_, _) => ArrangeColumns();
        SizeChanged += (_, _) => ArrangeColumns();
        SetEntryMode("Invoice");
        SetInvoicePaymentMethod("Cash");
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
            var selectedId = _selectedCustomer?.Id;
            await _db.InitializeAsync();
            _customers = await _db.GetCustomersAsync();
            _allLedgerEntries = await _db.GetAllCustomerLedgerEntriesAsync();

            _ledgerByCustomer = _allLedgerEntries
                .GroupBy(x => x.CustomerId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.CreatedUtc).ToList());

            _balances = _customers.ToDictionary(
                customer => customer.Id,
                customer => _ledgerByCustomer.TryGetValue(customer.Id, out var entries)
                    ? entries.Sum(x => x.Amount)
                    : 0m);

            _selectedCustomer = selectedId.HasValue
                ? _customers.FirstOrDefault(x => x.Id == selectedId.Value)
                : null;

            if (_selectedCustomer is null && _customers.Count > 0)
                _selectedCustomer = _customers[0];

            _customerCount.Text = $"{ToPersianDigits(_customers.Count.ToString())} مشتری فعال";
            RenderCustomerRows();
            await RefreshSelectedCustomerAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("مدیریت مشتریان", ex.Message, "باشه");
        }
    }

    private View BuildHeader()
    {
        var countCard = new Border
        {
            Padding = new Thickness(13, 8),
            Background = new SolidColorBrush(Colors.White),
            Stroke = new SolidColorBrush(Color.FromArgb("#E4E8F1")),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(13) },
            Content = new HorizontalStackLayout
            {
                FlowDirection = FlowDirection.RightToLeft,
                Spacing = 9,
                Children =
                {
                    new Border
                    {
                        WidthRequest = 34,
                        HeightRequest = 34,
                        Background = new SolidColorBrush(Color.FromArgb("#ECEBFF")),
                        StrokeThickness = 0,
                        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(10) },
                        Content = new Label
                        {
                            Text = "♙",
                            FontSize = 19,
                            TextColor = Color.FromArgb("#5038ED"),
                            HorizontalTextAlignment = TextAlignment.Center,
                            VerticalTextAlignment = TextAlignment.Center
                        }
                    },
                    new VerticalStackLayout
                    {
                        Spacing = 1,
                        Children =
                        {
                            new Label { Text = "تعداد مشتریان", FontSize = 10, TextColor = Color.FromArgb("#8290A5") },
                            _customerCount
                        }
                    }
                }
            }
        };

        var title = new VerticalStackLayout
        {
            Spacing = 3,
            HorizontalOptions = LayoutOptions.End,
            Children =
            {
                new Label
                {
                    Text = "داشبورد  ›  مدیریت مشتریان",
                    FontSize = 11,
                    TextColor = Color.FromArgb("#8B96A9"),
                    HorizontalTextAlignment = TextAlignment.End
                },
                new Label
                {
                    Text = "مشتریان و حساب‌ها",
                    FontSize = 24,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#101D33"),
                    HorizontalTextAlignment = TextAlignment.End
                }
            }
        };

        var grid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 12,
            FlowDirection = FlowDirection.LeftToRight,
            Children = { countCard, title }
        };
        Grid.SetColumn(title, 1);
        return grid;
    }

    private View BuildLeftColumn()
    {
        var firstNameField = Field("نام *", _firstName);
        var lastNameField = Field("نام خانوادگی *", _lastName);
        var firstAndLastName = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 9,
            FlowDirection = FlowDirection.RightToLeft,
            Children = { firstNameField, lastNameField }
        };
        Grid.SetColumn(lastNameField, 1);

        var fields = new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                firstAndLastName,
                Field("شماره تلفن *", _phone),
                Field("آدرس", _address),
                Field("توضیحات تکمیلی", _notes)
            }
        };

        var formHeader = HeaderWithIcon("ثبت مشتری جدید", "اطلاعات اصلی مشتری را وارد کنید.", "＋");
        var saveRow = new HorizontalStackLayout
        {
            FlowDirection = FlowDirection.RightToLeft,
            Children = { _saveCustomerButton }
        };

        var formCard = Card(new VerticalStackLayout
        {
            Spacing = 12,
            Children = { formHeader, fields, saveRow }
        }, 15);

        var directoryTitle = new VerticalStackLayout
        {
            Spacing = 2,
            Children =
            {
                SectionTitle("فهرست مشتریان"),
                new Label { Text = "برای مشاهده حساب، مشتری را انتخاب کنید.", FontSize = 10, TextColor = Color.FromArgb("#8B96A9") }
            }
        };
        var directoryCount = CountPill();
        var directoryHeader = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            FlowDirection = FlowDirection.RightToLeft,
            ColumnSpacing = 8,
            Children = { directoryTitle, directoryCount }
        };
        Grid.SetColumn(directoryCount, 1);

        var searchBorder = new Border
        {
            Padding = new Thickness(10, 0),
            Background = new SolidColorBrush(Colors.White),
            Stroke = new SolidColorBrush(Color.FromArgb("#E4E8F1")),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(11) },
            Content = _search
        };

        var directoryCard = Card(new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                directoryHeader,
                searchBorder,
                new Label
                {
                    Text = "ردیف قرمز نشان‌دهنده بدهی باز مشتری است.",
                    FontSize = 10,
                    TextColor = Color.FromArgb("#9A6B72")
                },
                _customerRows
            }
        }, 14);

        return new VerticalStackLayout
        {
            Spacing = 14,
            Children = { formCard, directoryCard }
        };
    }

    private View BuildRightColumn()
    {
        var accountActions = new HorizontalStackLayout
        {
            Spacing = 6,
            Children = { _paymentModeButton, _invoiceModeButton }
        };
        var accountTitle = new VerticalStackLayout
        {
            Spacing = 3,
            HorizontalOptions = LayoutOptions.End,
            Children =
            {
                SectionTitle("حساب مشتری", 17),
                new Label
                {
                    Text = "بدهی یا پرداخت جدید را برای مشتری انتخاب‌شده ثبت کنید.",
                    FontSize = 10,
                    TextColor = Color.FromArgb("#8B96A9"),
                    HorizontalTextAlignment = TextAlignment.End
                }
            }
        };
        var accountHeader = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 12,
            FlowDirection = FlowDirection.LeftToRight,
            Children = { accountActions, accountTitle }
        };
        Grid.SetColumn(accountTitle, 1);

        var summary = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 10,
            FlowDirection = FlowDirection.LeftToRight,
            Children = { _balanceCard, _selectedCustomerCard }
        };
        Grid.SetColumn(_selectedCustomerCard, 1);
        _selectedCustomerCard.Content = BuildSelectedCustomerSummary();
        _balanceCard.Content = new VerticalStackLayout
        {
            Spacing = 5,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Children = { _balanceCaption, _balanceValue }
        };
        _balanceCard.WidthRequest = 200;

        var paymentTypeTitle = new Label
        {
            Text = "نحوه تسویه فاکتور",
            FontSize = 11,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#3A4960"),
            HorizontalTextAlignment = TextAlignment.End
        };
        var paymentTypeGrid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 7,
            FlowDirection = FlowDirection.RightToLeft,
            Children = { _cashButton, _creditButton }
        };
        Grid.SetColumn(_creditButton, 1);
        _invoiceTypePanel.Children.Add(paymentTypeTitle);
        _invoiceTypePanel.Children.Add(paymentTypeGrid);

        var amountField = Field("مبلغ *", _amount);
        var dateField = Field("تاریخ ثبت", _entryDate);
        var amountDate = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 9,
            FlowDirection = FlowDirection.RightToLeft,
            Children = { amountField, dateField }
        };
        Grid.SetColumn(dateField, 1);

        var entryCard = Card(new VerticalStackLayout
        {
            Spacing = 11,
            Children =
            {
                accountHeader,
                summary,
                _invoiceTypePanel,
                amountDate,
                Field("شرح فاکتور / پرداخت", _description),
                _submitEntryButton
            }
        }, 17);

        var invoicesIcon = IconTile("▤");
        var invoicesTitle = new VerticalStackLayout
        {
            Spacing = 2,
            HorizontalOptions = LayoutOptions.End,
            Children =
            {
                SectionTitle("فاکتورهای اخیر"),
                new Label { Text = "آخرین فاکتورها و وضعیت تسویه آن‌ها", FontSize = 10, TextColor = Color.FromArgb("#8B96A9"), HorizontalTextAlignment = TextAlignment.End }
            }
        };
        var invoicesHeader = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            FlowDirection = FlowDirection.LeftToRight,
            ColumnSpacing = 10,
            Children = { invoicesIcon, invoicesTitle }
        };
        Grid.SetColumn(invoicesTitle, 1);

        var invoicesCard = Card(new VerticalStackLayout
        {
            Spacing = 10,
            Children = { invoicesHeader, _invoiceCount, _recentInvoices }
        }, 15);

        var ledgerCard = Card(new VerticalStackLayout
        {
            Spacing = 9,
            Children =
            {
                _ledgerHeading,
                new Label { Text = "سوابق بدهی و پرداخت مشتری انتخاب‌شده", FontSize = 10, TextColor = Color.FromArgb("#8B96A9") },
                _ledgerRows
            }
        }, 15);

        return new VerticalStackLayout
        {
            Spacing = 14,
            Children = { entryCard, invoicesCard, ledgerCard }
        };
    }

    private View BuildSelectedCustomerSummary()
    {
        var avatar = new Border
        {
            WidthRequest = 42,
            HeightRequest = 42,
            Background = new SolidColorBrush(Color.FromArgb("#5038ED")),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(12) },
            Content = _selectedInitial
        };
        var details = new VerticalStackLayout
        {
            Spacing = 3,
            VerticalOptions = LayoutOptions.Center,
            Children = { _selectedName, _selectedPhone }
        };
        var edit = _editSelectedButton;
        var grid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            FlowDirection = FlowDirection.LeftToRight,
            ColumnSpacing = 9,
            Children = { avatar, details, edit }
        };
        Grid.SetColumn(details, 1);
        Grid.SetColumn(edit, 2);
        return grid;
    }

    private void ArrangeColumns()
    {
        var width = _bodyGrid.Width > 0 ? _bodyGrid.Width : Width;
        if (width <= 0) return;
        var wide = width >= 1080;
        if (_lastWideLayout == wide) return;
        _lastWideLayout = wide;

        _bodyGrid.Children.Clear();
        _bodyGrid.ColumnDefinitions.Clear();
        _bodyGrid.RowDefinitions.Clear();

        if (wide)
        {
            _bodyGrid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
            _bodyGrid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(2.45, GridUnitType.Star)));
            _bodyGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            _bodyGrid.Children.Add(_leftColumn);
            Grid.SetColumn(_leftColumn, 0);
            _bodyGrid.Children.Add(_rightColumn);
            Grid.SetColumn(_rightColumn, 1);
        }
        else
        {
            _bodyGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            _bodyGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            _bodyGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            _bodyGrid.Children.Add(_rightColumn);
            Grid.SetRow(_rightColumn, 0);
            _bodyGrid.Children.Add(_leftColumn);
            Grid.SetRow(_leftColumn, 1);
        }
    }

    private void RenderCustomerRows()
    {
        _customerRows.Children.Clear();
        var term = _search.Text?.Trim() ?? "";
        var matching = _customers.Where(customer =>
            term.Length == 0 ||
            customer.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            customer.Phone.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();

        _customerCount.Text = $"{ToPersianDigits(_customers.Count.ToString())} مشتری فعال";

        if (matching.Count == 0)
        {
            _customerRows.Children.Add(EmptyMessage(term.Length == 0
                ? "هنوز مشتری ثبت نشده است."
                : "مشتری با این مشخصات پیدا نشد."));
            return;
        }

        foreach (var customer in matching)
        {
            var balance = _balances.TryGetValue(customer.Id, out var value) ? value : 0m;
            var debtor = balance > 0;
            var selected = _selectedCustomer?.Id == customer.Id;
            var background = debtor ? (selected ? "#FDE7E9" : "#FFF1F2") : (selected ? "#EEF0FF" : "#FFFFFF");
            var borderColor = debtor ? "#F3A5AD" : (selected ? "#B8B4FF" : "#E5EAF2");

            var info = new VerticalStackLayout
            {
                Spacing = 3,
                Children =
                {
                    new Label
                    {
                        Text = customer.Name,
                        FontSize = 12,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = Color.FromArgb("#17233A")
                    },
                    new Label
                    {
                        Text = string.IsNullOrWhiteSpace(customer.Phone) ? "شماره تماس ثبت نشده" : customer.Phone,
                        FontSize = 10,
                        TextColor = Color.FromArgb("#8995A8")
                    }
                }
            };

            var statusText = debtor
                ? $"بدهکار  {Money.Format(balance)}"
                : balance < 0
                    ? $"بستانکار  {Money.Format(Math.Abs(balance))}"
                    : "تسویه";
            var statusColor = debtor ? "#D61F3C" : balance < 0 ? "#07856B" : "#8A96A9";

            var status = new Label
            {
                Text = statusText,
                FontSize = 10,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb(statusColor),
                VerticalTextAlignment = TextAlignment.Center,
                HorizontalTextAlignment = TextAlignment.Start
            };
            var avatar = new Border
            {
                WidthRequest = 33,
                HeightRequest = 33,
                Background = new SolidColorBrush(Color.FromArgb(selected ? "#5038ED" : "#EEF1F7")),
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(10) },
                Content = new Label
                {
                    Text = FirstLetter(customer.Name),
                    FontSize = 14,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb(selected ? "#FFFFFF" : "#68768B"),
                    HorizontalTextAlignment = TextAlignment.Center,
                    VerticalTextAlignment = TextAlignment.Center
                }
            };
            var rowGrid = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                },
                FlowDirection = FlowDirection.LeftToRight,
                ColumnSpacing = 9,
                Children = { status, info, avatar }
            };
            Grid.SetColumn(info, 1);
            Grid.SetColumn(avatar, 2);

            var content = new VerticalStackLayout { Spacing = 4, Children = { rowGrid } };
            if (debtor && _ledgerByCustomer.TryGetValue(customer.Id, out var ledger))
            {
                var debtSources = ledger.Where(x => x.Amount > 0)
                    .Select(x => string.IsNullOrWhiteSpace(x.Description) ? "بدهی ثبت‌شده" : x.Description)
                    .Distinct()
                    .Take(2)
                    .ToList();
                if (debtSources.Count > 0)
                {
                    content.Children.Add(new Label
                    {
                        Text = "بدهی بابت: " + string.Join("، ", debtSources),
                        FontSize = 9,
                        TextColor = Color.FromArgb("#A52A3A"),
                        LineBreakMode = LineBreakMode.TailTruncation
                    });
                }
            }

            var row = new Border
            {
                Padding = new Thickness(10, 9),
                Background = new SolidColorBrush(Color.FromArgb(background)),
                Stroke = new SolidColorBrush(Color.FromArgb(borderColor)),
                StrokeThickness = selected ? 1.4 : 1,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(11) },
                Content = content
            };
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await SelectCustomerAsync(customer);
            row.GestureRecognizers.Add(tap);
            _customerRows.Children.Add(row);
        }
    }

    private async Task SelectCustomerAsync(Customer customer)
    {
        _selectedCustomer = customer;
        RenderCustomerRows();
        await RefreshSelectedCustomerAsync();
    }

    private async Task RefreshSelectedCustomerAsync()
    {
        _recentInvoices.Children.Clear();
        _ledgerRows.Children.Clear();

        if (_selectedCustomer is null)
        {
            _selectedName.Text = "مشتری انتخاب نشده است";
            _selectedPhone.Text = "برای ثبت فاکتور یا پرداخت، یک مشتری انتخاب کنید.";
            _selectedInitial.Text = "؟";
            _balanceCaption.Text = "مانده حساب";
            _balanceValue.Text = "—";
            _editSelectedButton.IsEnabled = false;
            _invoiceCount.Text = "۰ فاکتور";
            _recentInvoices.Children.Add(EmptyMessage("برای نمایش فاکتورها، ابتدا مشتری را انتخاب کنید."));
            _ledgerRows.Children.Add(EmptyMessage("گردش حسابی برای نمایش وجود ندارد."));
            return;
        }

        var customer = _selectedCustomer;
        _selectedName.Text = customer.Name;
        _selectedPhone.Text = customer.Phone;
        _selectedInitial.Text = FirstLetter(customer.Name);
        _editSelectedButton.IsEnabled = true;

        var entries = await _db.GetCustomerLedgerAsync(customer.Id);
        var balance = entries.Sum(x => x.Amount);
        _balanceCaption.Text = balance > 0 ? "مانده بدهی" : balance < 0 ? "مانده بستانکاری" : "وضعیت حساب";
        _balanceValue.Text = balance > 0
            ? Money.Format(balance)
            : balance < 0
                ? Money.Format(Math.Abs(balance))
                : "تسویه شده";
        _balanceCaption.TextColor = Color.FromArgb(balance > 0 ? "#C21E3A" : "#0A826A");
        _balanceValue.TextColor = Color.FromArgb(balance > 0 ? "#C21E3A" : "#0A826A");
        _balanceCard.Background = new SolidColorBrush(Color.FromArgb(balance > 0 ? "#FFF0F1" : "#EAF8F2"));
        _balanceCard.Stroke = new SolidColorBrush(Color.FromArgb(balance > 0 ? "#FFE0E4" : "#CDEFE1"));

        var sales = await _db.GetCustomerSalesAsync(customer.Id);
        var saleItems = await _db.GetCustomerSaleItemsAsync(customer.Id);
        var salesById = sales.ToDictionary(x => x.Id);

        _invoiceCount.Text = $"{ToPersianDigits(sales.Count.ToString())} فاکتور";
        if (sales.Count == 0)
        {
            _recentInvoices.Children.Add(EmptyMessage("برای این مشتری هنوز فاکتور فروشی ثبت نشده است."));
        }
        else
        {
            foreach (var sale in sales.OrderByDescending(x => x.SoldAtUtc).Take(6))
            {
                var items = saleItems.Where(x => x.SaleId == sale.Id).ToList();
                var summary = items.Count == 0
                    ? "جزئیات فاکتور ثبت نشده است."
                    : string.Join("، ", items.Select(x => $"{x.ProductName} × {x.Quantity}").Take(2));
                _recentInvoices.Children.Add(CreateInvoiceRow(sale, summary));
            }
        }

        if (entries.Count == 0)
        {
            _ledgerRows.Children.Add(EmptyMessage("تراکنش حسابی ثبت نشده است."));
        }
        else
        {
            foreach (var entry in entries.OrderByDescending(x => x.CreatedUtc).Take(8))
            {
                var reference = entry.SaleId > 0 && salesById.TryGetValue(entry.SaleId, out var sale)
                    ? "فاکتور " + sale.InvoiceNumber
                    : "ثبت حساب دستی";
                var amountText = entry.Amount > 0
                    ? $"بدهی: {Money.Format(entry.Amount)}"
                    : $"پرداخت: {Money.Format(Math.Abs(entry.Amount))}";
                _ledgerRows.Children.Add(new Border
                {
                    Padding = new Thickness(10, 8),
                    Background = new SolidColorBrush(Color.FromArgb(entry.Amount > 0 ? "#FFF3F4" : "#EFFAF5")),
                    Stroke = new SolidColorBrush(Color.FromArgb(entry.Amount > 0 ? "#FFD8DE" : "#D0F0E2")),
                    StrokeThickness = 1,
                    StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(9) },
                    Content = new Grid
                    {
                        ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
                        ColumnSpacing = 10,
                        FlowDirection = FlowDirection.RightToLeft,
                        Children =
                        {
                            new VerticalStackLayout
                            {
                                Spacing = 2,
                                Children =
                                {
                                    new Label { Text = reference, FontSize = 10, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#46536A") },
                                    new Label { Text = entry.Description, FontSize = 10, TextColor = Color.FromArgb("#8793A6") },
                                    new Label { Text = entry.CreatedUtc.ToLocalTime().ToString("yyyy/MM/dd HH:mm"), FontSize = 9, TextColor = Color.FromArgb("#9AA5B5") }
                                }
                            },
                            new Label
                            {
                                Text = amountText,
                                FontSize = 11,
                                FontAttributes = FontAttributes.Bold,
                                TextColor = Color.FromArgb(entry.Amount > 0 ? "#C21E3A" : "#07856B"),
                                VerticalTextAlignment = TextAlignment.Center
                            }
                        }
                    }
                });
            }
        }
    }

    private View CreateInvoiceRow(Sale sale, string summary)
    {
        var statusText = sale.PaymentMethod == "Credit" ? "نسیه / بدهکار" : "نقدی / تسویه";
        var statusColor = sale.PaymentMethod == "Credit" ? "#D61F3C" : "#07856B";
        var details = new VerticalStackLayout
        {
            Spacing = 3,
            Children =
            {
                new Label { Text = sale.InvoiceNumber, FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#17233A") },
                new Label { Text = summary, FontSize = 10, TextColor = Color.FromArgb("#77849A"), LineBreakMode = LineBreakMode.TailTruncation },
                new Label { Text = sale.SoldAtLocal.ToString("yyyy/MM/dd"), FontSize = 9, TextColor = Color.FromArgb("#9AA5B5") }
            }
        };
        var amount = new VerticalStackLayout
        {
            Spacing = 4,
            HorizontalOptions = LayoutOptions.End,
            Children =
            {
                new Label { Text = Money.Format(sale.TotalAmount), FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#17233A"), HorizontalTextAlignment = TextAlignment.End },
                new Label { Text = statusText, FontSize = 9, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(statusColor), HorizontalTextAlignment = TextAlignment.End }
            }
        };
        var open = SmallButton("مشاهده", "#EEF0FF", "#4F3BE8");
        open.Clicked += async (_, _) => await Navigation.PushAsync(new InvoicePage(_db, sale));

        var grid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Auto) },
            FlowDirection = FlowDirection.LeftToRight,
            ColumnSpacing = 12,
            Children = { details, amount, open }
        };
        Grid.SetColumn(amount, 1);
        Grid.SetColumn(open, 2);

        return new Border
        {
            Padding = new Thickness(11, 9),
            Background = new SolidColorBrush(Colors.White),
            Stroke = new SolidColorBrush(Color.FromArgb("#E8ECF3")),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(10) },
            Content = grid
        };
    }

    private async Task SaveCustomerAsync()
    {
        var firstName = _firstName.Text?.Trim() ?? "";
        var lastName = _lastName.Text?.Trim() ?? "";
        var phone = _phone.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(firstName) ||
            string.IsNullOrWhiteSpace(lastName) ||
            string.IsNullOrWhiteSpace(phone))
        {
            await DisplayAlert("اطلاعات مشتری", "نام، نام خانوادگی و شماره تلفن الزامی هستند.", "باشه");
            return;
        }

        try
        {
            var wasEditing = _editingCustomerId > 0;
            var editingId = _editingCustomerId;
            var customer = new Customer
            {
                Id = editingId,
                Name = $"{firstName} {lastName}".Trim(),
                Phone = phone,
                Address = _address.Text?.Trim() ?? "",
                Notes = _notes.Text?.Trim() ?? ""
            };
            var savedId = await _db.SaveCustomerAsync(customer);
            var id = wasEditing ? editingId : savedId;
            _selectedCustomer = new Customer { Id = id };
            ResetCustomerForm();
            await RefreshPageAsync();
            await DisplayAlert("مدیریت مشتریان", wasEditing ? "اطلاعات مشتری به‌روزرسانی شد." : "مشتری با موفقیت ثبت شد.", "باشه");
        }
        catch (Exception ex)
        {
            await DisplayAlert("ثبت مشتری", ex.Message, "باشه");
        }
    }

    private void BeginEditSelectedCustomer()
    {
        if (_selectedCustomer is null) return;
        _editingCustomerId = _selectedCustomer.Id;
        var nameParts = _selectedCustomer.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        _firstName.Text = nameParts.FirstOrDefault() ?? "";
        _lastName.Text = nameParts.Length > 1 ? string.Join(" ", nameParts.Skip(1)) : "";
        _phone.Text = _selectedCustomer.Phone;
        _address.Text = _selectedCustomer.Address;
        _notes.Text = _selectedCustomer.Notes;
        _saveCustomerButton.Text = "ذخیره تغییرات مشتری  ✓";
    }

    private void ResetCustomerForm()
    {
        _editingCustomerId = 0;
        _firstName.Text = "";
        _lastName.Text = "";
        _phone.Text = "";
        _address.Text = "";
        _notes.Text = "";
        _saveCustomerButton.Text = "ذخیره اطلاعات مشتری  ✓";
    }

    private async Task SubmitAccountEntryAsync()
    {
        if (_selectedCustomer is null)
        {
            await DisplayAlert("انتخاب مشتری", "ابتدا یک مشتری را از فهرست انتخاب کنید.", "باشه");
            return;
        }

        decimal amount;
        try
        {
            amount = Money.ParseInput(_amount.Text);
            if (amount <= 0)
                throw new FormatException("مبلغ باید بیشتر از صفر باشد.");
        }
        catch (Exception ex)
        {
            await DisplayAlert("مبلغ نامعتبر", ex.Message, "باشه");
            return;
        }

        var description = _description.Text?.Trim();
        if (string.IsNullOrWhiteSpace(description))
            description = _entryMode == "Invoice" ? "فاکتور دستی مشتری" : "دریافت وجه از مشتری";

        var selectedDate = _entryDate.Date ?? DateTime.Today;
        var localDate = DateTime.SpecifyKind(selectedDate.Date.AddHours(12), DateTimeKind.Local);
        try
        {
            if (_entryMode == "Invoice")
            {
                var sale = await _db.CreateManualCustomerInvoiceAsync(
                    _selectedCustomer.Id,
                    amount,
                    description,
                    localDate.ToUniversalTime(),
                    _invoicePaymentMethod);

                _amount.Text = "";
                _description.Text = "";
                await RefreshPageAsync();
                await Navigation.PushAsync(new InvoicePage(_db, sale));
            }
            else
            {
                await _db.AddCustomerLedgerEntryAsync(
                    _selectedCustomer.Id,
                    -amount,
                    description,
                    localDate.ToUniversalTime());

                _amount.Text = "";
                _description.Text = "";
                await RefreshPageAsync();
                await DisplayAlert("ثبت پرداخت", "پرداخت مشتری با موفقیت در گردش حساب ثبت شد.", "باشه");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("ثبت اطلاعات حساب", ex.Message, "باشه");
        }
    }

    private void SetEntryMode(string mode)
    {
        _entryMode = mode;
        var invoice = mode == "Invoice";
        StyleModeButton(_invoiceModeButton, invoice);
        StyleModeButton(_paymentModeButton, !invoice);
        _invoiceTypePanel.IsVisible = invoice;
        _submitEntryButton.Text = invoice ? "ثبت فاکتور جدید  ＋" : "ثبت پرداخت مشتری  ✓";
        _submitEntryButton.BackgroundColor = Color.FromArgb(invoice ? "#5038ED" : "#07856B");
    }

    private void SetInvoicePaymentMethod(string method)
    {
        _invoicePaymentMethod = method;
        StylePaymentTypeButton(_cashButton, method == "Cash");
        StylePaymentTypeButton(_creditButton, method == "Credit");
    }

    private static void StyleModeButton(Button button, bool selected)
    {
        button.BackgroundColor = Color.FromArgb(selected ? "#5038ED" : "#F1F4F9");
        button.TextColor = Color.FromArgb(selected ? "#FFFFFF" : "#64748B");
        button.BorderColor = Color.FromArgb(selected ? "#5038ED" : "#E4E8F1");
        button.BorderWidth = 1;
    }

    private static void StylePaymentTypeButton(Button button, bool selected)
    {
        button.BackgroundColor = Color.FromArgb(selected ? "#FFFFFF" : "#F1F4F9");
        button.TextColor = Color.FromArgb(selected ? "#5038ED" : "#64748B");
        button.BorderColor = Color.FromArgb(selected ? "#D9D5FF" : "#E4E8F1");
        button.BorderWidth = selected ? 1.2 : 1;
    }

    private static View HeaderWithIcon(string title, string subtitle, string glyph)
    {
        var icon = IconTile(glyph);
        var text = new VerticalStackLayout
        {
            Spacing = 2,
            HorizontalOptions = LayoutOptions.End,
            Children =
            {
                SectionTitle(title),
                new Label { Text = subtitle, FontSize = 10, TextColor = Color.FromArgb("#8B96A9"), HorizontalTextAlignment = TextAlignment.End }
            }
        };
        var grid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 9,
            FlowDirection = FlowDirection.LeftToRight,
            Children = { icon, text }
        };
        Grid.SetColumn(text, 1);
        return grid;
    }

    private static View CountPill() => new Border
    {
        Padding = new Thickness(9, 4),
        Background = new SolidColorBrush(Color.FromArgb("#F1F4F9")),
        StrokeThickness = 0,
        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(10) },
        Content = new Label { Text = "مشتریان", FontSize = 9, TextColor = Color.FromArgb("#6F7C91") }
    };

    private static View IconTile(string glyph) => new Border
    {
        WidthRequest = 37,
        HeightRequest = 37,
        Background = new SolidColorBrush(Color.FromArgb("#F0F2FF")),
        StrokeThickness = 0,
        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(11) },
        Content = new Label
        {
            Text = glyph,
            FontSize = 18,
            TextColor = Color.FromArgb("#5038ED"),
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center
        }
    };

    private static View Field(string label, View input)
    {
        var caption = new Label
        {
            Text = label,
            FontSize = 11,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#39465D"),
            HorizontalTextAlignment = TextAlignment.End
        };
        return new VerticalStackLayout
        {
            Spacing = 5,
            Children =
            {
                caption,
                new Border
                {
                    Padding = new Thickness(10, 1),
                    Background = new SolidColorBrush(Colors.White),
                    Stroke = new SolidColorBrush(Color.FromArgb("#E2E7EF")),
                    StrokeThickness = 1,
                    StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(10) },
                    Content = input
                }
            }
        };
    }

    private static Entry MakeEntry(string placeholder, Keyboard? keyboard = null) => new()
    {
        Placeholder = placeholder,
        Keyboard = keyboard ?? Keyboard.Default,
        TextColor = Color.FromArgb("#18243A"),
        PlaceholderColor = Color.FromArgb("#98A4B7"),
        FontSize = 12,
        HeightRequest = 39,
        Margin = 0,
        BackgroundColor = Colors.Transparent,
        FlowDirection = FlowDirection.RightToLeft
    };

    private static Label SectionTitle(string text, double size = 15) => new()
    {
        Text = text,
        FontSize = size,
        FontAttributes = FontAttributes.Bold,
        TextColor = Color.FromArgb("#17233A")
    };

    private static Button SmallButton(string text, string background, string foreground) => new()
    {
        Text = text,
        FontSize = 10,
        Padding = new Thickness(11, 5),
        HeightRequest = 34,
        MinimumHeightRequest = 34,
        CornerRadius = 9,
        BackgroundColor = Color.FromArgb(background),
        TextColor = Color.FromArgb(foreground),
        BorderColor = Color.FromArgb("#E4E8F1"),
        BorderWidth = 1
    };

    private static Button ActionButton(string text, string background, Color foreground) => new()
    {
        Text = text,
        FontSize = 12,
        FontAttributes = FontAttributes.Bold,
        Padding = new Thickness(16, 8),
        HeightRequest = 43,
        MinimumHeightRequest = 43,
        CornerRadius = 10,
        BackgroundColor = Color.FromArgb(background),
        TextColor = foreground,
        HorizontalOptions = LayoutOptions.Fill
    };

    private static Border Card(View content, double padding) => new()
    {
        Padding = new Thickness(padding),
        Background = new SolidColorBrush(Colors.White),
        Stroke = new SolidColorBrush(Color.FromArgb("#E4E8F1")),
        StrokeThickness = 1,
        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(15) },
        Content = content
    };

    private static Label EmptyMessage(string text) => new()
    {
        Text = text,
        FontSize = 11,
        TextColor = Color.FromArgb("#8B96A9"),
        Margin = new Thickness(2, 6)
    };

    private static string FirstLetter(string? name) =>
        string.IsNullOrWhiteSpace(name) ? "؟" : name.Trim()[0].ToString();

    private static string ToPersianDigits(string value)
    {
        var digits = new[] { '۰', '۱', '۲', '۳', '۴', '۵', '۶', '۷', '۸', '۹' };
        return string.Concat(value.Select(ch => ch is >= '0' and <= '9' ? digits[ch - '0'] : ch));
    }
}