using AdvancedShoppingApp.Models;
using AdvancedShoppingApp.Services;
using Microsoft.Maui.Controls.Shapes;
using System.Globalization;

namespace AdvancedShoppingApp;

public sealed class CustomersPage : ContentPage
{
    private readonly StoreDatabase _db;
    private readonly Entry _name = MakeEntry("نام و نام خانوادگی مشتری");
    private readonly Entry _phone = MakeEntry("شماره تماس", Keyboard.Telephone);
    private readonly Entry _address = MakeEntry("نشانی");
    private readonly Entry _note = MakeEntry("توضیحات مشتری");
    private readonly Entry _amount = MakeEntry("مبلغ (واحد انتخاب‌شده)", Keyboard.Numeric);
    private readonly Entry _details = MakeEntry("شرح بدهی یا پرداخت");
    private readonly SearchBar _search = new()
    {
        Placeholder = "جستجوی نام یا شماره تماس مشتری",
        FontSize = 12,
        HeightRequest = 40,
        BackgroundColor = Colors.White,
        TextColor = Color.FromArgb("#172B4D"),
        PlaceholderColor = Color.FromArgb("#94A3B8")
    };
    private readonly Picker _customerPicker = new()
    {
        Title = "انتخاب مشتری",
        TextColor = Color.FromArgb("#172B4D"),
        FontSize = 12,
        HeightRequest = 37
    };
    private readonly Label _balance = new()
    {
        Text = "مشتری انتخاب نشده است",
        FontSize = 12,
        FontAttributes = FontAttributes.Bold,
        TextColor = Color.FromArgb("#172B4D")
    };
    private readonly VerticalStackLayout _customerRows = new() { Spacing = 6 };
    private readonly VerticalStackLayout _purchaseHistory = new() { Spacing = 6 };
    private readonly VerticalStackLayout _ledgerHistory = new() { Spacing = 5 };
    private List<Customer> _customers = new();
    private Dictionary<int, List<CustomerLedgerEntry>> _ledgerByCustomer = new();
    private Dictionary<int, decimal> _balances = new();
    private Customer? _selectedCustomer;
    private bool _syncingPicker;

    public CustomersPage(StoreDatabase database)
    {
        _db = database;
        Title = "مشتریان و بدهکاران";
        FlowDirection = FlowDirection.RightToLeft;
        BackgroundColor = Color.FromArgb("#F4F7FB");

        var saveCustomer = SmallButton("ثبت مشخصات مشتری", "#2457C5", Colors.White, 150);
        saveCustomer.Clicked += async (_, _) => await SaveCustomerAsync();

        var infoFields = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            },
            ColumnSpacing = 8,
            RowSpacing = 7
        };
        infoFields.Children.Add(_name);
        infoFields.Children.Add(_phone);
        Grid.SetColumn(_phone, 1);
        infoFields.Children.Add(_address);
        Grid.SetRow(_address, 1);
        Grid.SetColumnSpan(_address, 2);
        infoFields.Children.Add(_note);
        Grid.SetRow(_note, 2);
        Grid.SetColumnSpan(_note, 2);

        var infoCard = Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                SectionTitle("مشخصات مشتری"),
                infoFields,
                saveCustomer
            }
        });

        var refresh = SmallButton("بروزرسانی", "#E8F0FF", Color.FromArgb("#2457C5"), 94);
        refresh.Clicked += async (_, _) => await RefreshAsync();
        var directoryHeader = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            ColumnSpacing = 8,
            Children = { SectionTitle("فهرست مشتریان"), refresh }
        };
        Grid.SetColumn(refresh, 1);
        _search.TextChanged += (_, _) => RenderCustomerRows();

        var directoryCard = Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                directoryHeader,
                _search,
                new Label
                {
                    Text = "برای مشاهده سوابق، روی ردیف مشتری بزنید. ردیف قرمز یعنی مشتری بدهکار است.",
                    FontSize = 10,
                    TextColor = Color.FromArgb("#64748B")
                },
                _customerRows
            }
        });

        _customerPicker.ItemDisplayBinding = new Binding(nameof(Customer.Name));
        _customerPicker.SelectedIndexChanged += async (_, _) =>
        {
            if (_syncingPicker) return;
            _selectedCustomer = _customerPicker.SelectedItem as Customer;
            await RefreshSelectedCustomerAsync();
        };

        var amountDetails = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            },
            ColumnSpacing = 8,
            Children = { _amount, _details }
        };
        Grid.SetColumn(_details, 1);

        var debt = SmallButton("ثبت بدهی", "#B45309", Colors.White, 115);
        debt.Clicked += async (_, _) => await AddLedgerEntryAsync(false);
        var payment = SmallButton("ثبت پرداخت مشتری", "#087F70", Colors.White, 145);
        payment.Clicked += async (_, _) => await AddLedgerEntryAsync(true);

        var accountActions = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            },
            ColumnSpacing = 8,
            Children = { debt, payment }
        };
        Grid.SetColumn(payment, 1);

        var accountCard = Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                SectionTitle("حساب مشتری"),
                _customerPicker,
                _balance,
                amountDetails,
                accountActions
            }
        });

        var purchaseCard = Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                SectionTitle("سابقه خرید مشتری"),
                _purchaseHistory
            }
        });

        var ledgerCard = Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                SectionTitle("سوابق بدهی و پرداخت"),
                _ledgerHistory
            }
        });

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(12, 10),
                Spacing = 9,
                Children =
                {
                    SectionTitle("مشتریان و بدهکاران", 21),
                    infoCard,
                    directoryCard,
                    accountCard,
                    purchaseCard,
                    ledgerCard
                }
            }
        };
    }

    private static Entry MakeEntry(string placeholder, Keyboard? keyboard = null) => new()
    {
        Placeholder = placeholder,
        Keyboard = keyboard ?? Keyboard.Default,
        TextColor = Color.FromArgb("#172B4D"),
        PlaceholderColor = Color.FromArgb("#8493A8"),
        FontSize = 12,
        HeightRequest = 37,
        Margin = 0,
        BackgroundColor = Colors.White
    };

    private static Label SectionTitle(string text, double size = 15) => new()
    {
        Text = text,
        FontSize = size,
        FontAttributes = FontAttributes.Bold,
        TextColor = Color.FromArgb("#172B4D")
    };

    private static Button SmallButton(string text, string background, Color foreground, double width = -1) => new()
    {
        Text = text,
        FontSize = 11,
        Padding = new Thickness(11, 5),
        HeightRequest = 35,
        MinimumHeightRequest = 35,
        WidthRequest = width > 0 ? width : -1,
        CornerRadius = 8,
        BackgroundColor = Color.FromArgb(background),
        TextColor = foreground,
        HorizontalOptions = LayoutOptions.Start
    };

    private static Border Card(View content) => new()
    {
        Padding = new Thickness(12),
        Background = new SolidColorBrush(Colors.White),
        Stroke = new SolidColorBrush(Color.FromArgb("#E2E8F0")),
        StrokeThickness = 1,
        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(13) },
        Content = content
    };

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshPageAsync();
    }

    public Task RefreshPageAsync() => RefreshAsync();

    private async Task SaveCustomerAsync()
    {
        if (string.IsNullOrWhiteSpace(_name.Text))
        {
            await DisplayAlert("نام مشتری", "نام مشتری الزامی است.", "باشه");
            return;
        }

        try
        {
            await _db.SaveCustomerAsync(new Customer
            {
                Name = _name.Text.Trim(),
                Phone = _phone.Text?.Trim() ?? "",
                Address = _address.Text?.Trim() ?? "",
                Notes = _note.Text?.Trim() ?? ""
            });

            _name.Text = _phone.Text = _address.Text = _note.Text = "";
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("ثبت مشتری", ex.Message, "باشه");
        }
    }

    private async Task RefreshAsync()
    {
        try
        {
            var previousId = _selectedCustomer?.Id ?? (_customerPicker.SelectedItem as Customer)?.Id;
            _customers = await _db.GetCustomersAsync();
            var allEntries = await _db.GetAllCustomerLedgerEntriesAsync();
            _ledgerByCustomer = allEntries
                .GroupBy(x => x.CustomerId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.CreatedUtc).ToList());
            _balances = _customers.ToDictionary(
                customer => customer.Id,
                customer => _ledgerByCustomer.TryGetValue(customer.Id, out var entries)
                    ? entries.Sum(x => x.Amount)
                    : 0m);

            _syncingPicker = true;
            _customerPicker.ItemsSource = null;
            _customerPicker.ItemsSource = _customers;
            _customerPicker.SelectedItem = _customers.FirstOrDefault(x => x.Id == previousId);
            _selectedCustomer = _customerPicker.SelectedItem as Customer;
            _syncingPicker = false;

            RenderCustomerRows();
            await RefreshSelectedCustomerAsync();
        }
        catch (Exception ex)
        {
            _syncingPicker = false;
            await DisplayAlert("فهرست مشتریان", ex.Message, "باشه");
        }
    }

    private void RenderCustomerRows()
    {
        _customerRows.Children.Clear();
        var term = _search.Text?.Trim() ?? "";
        var matching = _customers.Where(customer =>
            term.Length == 0 ||
            customer.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            customer.Phone.Contains(term, StringComparison.OrdinalIgnoreCase));

        if (!matching.Any())
        {
            _customerRows.Children.Add(new Label
            {
                Text = term.Length == 0 ? "هنوز مشتری ثبت نشده است." : "مشتری با این مشخصات پیدا نشد.",
                FontSize = 11,
                TextColor = Color.FromArgb("#64748B"),
                Margin = new Thickness(2, 5)
            });
            return;
        }

        foreach (var customer in matching)
        {
            var due = _balances.TryGetValue(customer.Id, out var value) ? value : 0m;
            var isDebtor = due > 0;
            var background = isDebtor ? "#FEF2F2" : "#FFFFFF";
            var borderColor = isDebtor ? "#FCA5A5" : "#E2E8F0";
            var content = new VerticalStackLayout
            {
                Spacing = 3,
                Children =
                {
                    new Label
                    {
                        Text = customer.Name,
                        FontSize = 12,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = Color.FromArgb("#172B4D")
                    },
                    new Label
                    {
                        Text = string.IsNullOrWhiteSpace(customer.Phone) ? "شماره تماس ثبت نشده" : customer.Phone,
                        FontSize = 10,
                        TextColor = Color.FromArgb("#64748B")
                    }
                }
            };

            if (isDebtor)
            {
                content.Children.Add(new Label
                {
                    Text = $"بدهکار: {Money.Format(due)}",
                    FontSize = 11,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#B91C1C")
                });

                if (_ledgerByCustomer.TryGetValue(customer.Id, out var entries))
                {
                    var origins = entries.Where(x => x.Amount > 0)
                        .Select(x => string.IsNullOrWhiteSpace(x.Description) ? "بدهی ثبت‌شده" : x.Description)
                        .Distinct()
                        .Take(2)
                        .ToList();
                    if (origins.Count > 0)
                    {
                        content.Children.Add(new Label
                        {
                            Text = "بدهی بابت: " + string.Join("، ", origins),
                            FontSize = 10,
                            TextColor = Color.FromArgb("#991B1B"),
                            LineBreakMode = LineBreakMode.TailTruncation
                        });
                    }
                }
            }
            else
            {
                content.Children.Add(new Label
                {
                    Text = due < 0 ? $"بستانکار: {Money.Format(Math.Abs(due))}" : "بدون بدهی",
                    FontSize = 10,
                    TextColor = due < 0 ? Color.FromArgb("#087F70") : Color.FromArgb("#64748B")
                });
            }

            var row = new Border
            {
                Padding = new Thickness(10, 8),
                Background = new SolidColorBrush(Color.FromArgb(background)),
                Stroke = new SolidColorBrush(Color.FromArgb(borderColor)),
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(10) },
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
        _syncingPicker = true;
        _customerPicker.SelectedItem = _customers.FirstOrDefault(x => x.Id == customer.Id);
        _syncingPicker = false;
        await RefreshSelectedCustomerAsync();
    }

    private async Task RefreshSelectedCustomerAsync()
    {
        _purchaseHistory.Children.Clear();
        _ledgerHistory.Children.Clear();

        if (_selectedCustomer is null)
        {
            _balance.Text = "مشتری انتخاب نشده است";
            _purchaseHistory.Children.Add(EmptyMessage("برای مشاهده سابقه خرید، یک مشتری انتخاب کنید."));
            _ledgerHistory.Children.Add(EmptyMessage("سابقه بدهی و پرداخت نمایش داده نشده است."));
            return;
        }

        var customer = _selectedCustomer;
        var entries = await _db.GetCustomerLedgerAsync(customer.Id);
        var currentBalance = entries.Sum(x => x.Amount);
        _balance.Text = currentBalance > 0
            ? $"مانده بدهی: {Money.Format(currentBalance)}"
            : currentBalance < 0
                ? $"مانده بستانکاری: {Money.Format(Math.Abs(currentBalance))}"
                : "حساب مشتری تسویه است";
        _balance.TextColor = currentBalance > 0
            ? Color.FromArgb("#B91C1C")
            : Color.FromArgb("#087F70");

        var sales = await _db.GetCustomerSalesAsync(customer.Id);
        var saleItems = await _db.GetCustomerSaleItemsAsync(customer.Id);
        var salesById = sales.ToDictionary(x => x.Id);

        if (sales.Count == 0)
        {
            _purchaseHistory.Children.Add(EmptyMessage("برای این مشتری هنوز فاکتور فروشی ثبت نشده است."));
        }
        else
        {
            foreach (var sale in sales.OrderByDescending(x => x.SoldAtUtc))
            {
                var items = saleItems.Where(x => x.SaleId == sale.Id).ToList();
                var itemSummary = items.Count == 0
                    ? "اقلام فاکتور در دسترس نیست."
                    : string.Join("، ", items.Select(x => $"{x.ProductName} × {x.Quantity}"));

                var details = new VerticalStackLayout
                {
                    Spacing = 3,
                    Children =
                    {
                        new Label
                        {
                            Text = sale.InvoiceNumber,
                            FontSize = 11,
                            FontAttributes = FontAttributes.Bold,
                            TextColor = Color.FromArgb("#172B4D")
                        },
                        new Label
                        {
                            Text = $"{sale.SoldAtLocal:yyyy/MM/dd  HH:mm}  |  {sale.PaymentMethodTitle}",
                            FontSize = 10,
                            TextColor = Color.FromArgb("#64748B")
                        },
                        new Label
                        {
                            Text = itemSummary,
                            FontSize = 10,
                            TextColor = Color.FromArgb("#475569"),
                            LineBreakMode = LineBreakMode.TailTruncation
                        },
                        new Label
                        {
                            Text = $"مبلغ فاکتور: {Money.Format(sale.TotalAmount)}",
                            FontSize = 11,
                            FontAttributes = FontAttributes.Bold,
                            TextColor = sale.PaymentMethod == "Credit"
                                ? Color.FromArgb("#B91C1C")
                                : Color.FromArgb("#087F70")
                        }
                    }
                };

                var invoiceButton = SmallButton("مشاهده فاکتور", "#E8F0FF", Color.FromArgb("#2457C5"), 104);
                invoiceButton.Clicked += async (_, _) =>
                    await Navigation.PushAsync(new InvoicePage(_db, sale));

                var purchaseContent = new Grid
                {
                    ColumnDefinitions =
                    {
                        new ColumnDefinition(GridLength.Star),
                        new ColumnDefinition(GridLength.Auto)
                    },
                    ColumnSpacing = 8,
                    Children = { details, invoiceButton }
                };
                Grid.SetColumn(invoiceButton, 1);

                _purchaseHistory.Children.Add(new Border
                {
                    Padding = new Thickness(9),
                    Background = new SolidColorBrush(Colors.White),
                    Stroke = new SolidColorBrush(Color.FromArgb("#E2E8F0")),
                    StrokeThickness = 1,
                    StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(10) },
                    Content = purchaseContent
                });
            }
        }

        if (entries.Count == 0)
        {
            _ledgerHistory.Children.Add(EmptyMessage("تراکنش حسابی ثبت نشده است."));
        }
        else
        {
            foreach (var entry in entries.OrderByDescending(x => x.CreatedUtc))
            {
                var reference = entry.SaleId > 0 && salesById.TryGetValue(entry.SaleId, out var sale)
                    ? $"فاکتور: {sale.InvoiceNumber}"
                    : entry.SaleId > 0 ? $"شناسه فاکتور: {entry.SaleId}" : "ثبت حساب دستی";

                _ledgerHistory.Children.Add(new Border
                {
                    Padding = new Thickness(9, 7),
                    Background = new SolidColorBrush(Color.FromArgb(entry.Amount > 0 ? "#FEF2F2" : "#ECFDF5")),
                    Stroke = new SolidColorBrush(Color.FromArgb(entry.Amount > 0 ? "#FECACA" : "#A7F3D0")),
                    StrokeThickness = 1,
                    StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(9) },
                    Content = new VerticalStackLayout
                    {
                        Spacing = 2,
                        Children =
                        {
                            new Label
                            {
                                Text = $"{entry.CreatedUtc.ToLocalTime():yyyy/MM/dd HH:mm}  |  {reference}",
                                FontSize = 10,
                                TextColor = Color.FromArgb("#64748B")
                            },
                            new Label
                            {
                                Text = entry.Description,
                                FontSize = 11,
                                TextColor = Color.FromArgb("#334155")
                            },
                            new Label
                            {
                                Text = entry.Amount > 0
                                    ? $"بدهی: {Money.Format(entry.Amount)}"
                                    : $"پرداخت: {Money.Format(Math.Abs(entry.Amount))}",
                                FontSize = 11,
                                FontAttributes = FontAttributes.Bold,
                                TextColor = Color.FromArgb(entry.Amount > 0 ? "#B91C1C" : "#047857")
                            }
                        }
                    }
                });
            }
        }
    }

    private static Label EmptyMessage(string text) => new()
    {
        Text = text,
        FontSize = 11,
        TextColor = Color.FromArgb("#64748B"),
        Margin = new Thickness(2, 4)
    };

    private async Task AddLedgerEntryAsync(bool isPayment)
    {
        var customer = _customerPicker.SelectedItem as Customer ?? _selectedCustomer;
        if (customer is null)
        {
            await DisplayAlert("مشتری", "ابتدا یک مشتری را انتخاب کنید.", "باشه");
            return;
        }

        var digits = (_amount.Text ?? "")
            .Replace('۰', '0').Replace('۱', '1').Replace('۲', '2').Replace('۳', '3')
            .Replace('۴', '4').Replace('۵', '5').Replace('۶', '6').Replace('۷', '7')
            .Replace('۸', '8').Replace('۹', '9').Replace('٬', ',').Replace('٫', '.');

        if (!decimal.TryParse(digits, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) || value <= 0)
        {
            await DisplayAlert("مبلغ", "مبلغ مثبت و معتبر وارد کنید.", "باشه");
            return;
        }

        try
        {
            var description = _details.Text?.Trim();
            if (string.IsNullOrWhiteSpace(description))
                description = isPayment ? "دریافت وجه" : "ثبت بدهی";

            await _db.AddCustomerLedgerEntryAsync(
                customer.Id,
                isPayment ? -Money.ToStored(value) : Money.ToStored(value),
                description);

            _amount.Text = _details.Text = "";
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("ثبت حساب مشتری", ex.Message, "باشه");
        }
    }
}