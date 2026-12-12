using AdvancedShoppingApp.Models;
using AdvancedShoppingApp.Services;
using System.Globalization;
using System.Text;

namespace AdvancedShoppingApp;

public partial class MainPage : ContentPage
{
    private readonly StoreDatabase _database;
    private readonly List<CartLine> _cart = new();
    private bool _loadingSalesCategories;

    public MainPage(StoreDatabase database)
    {
        InitializeComponent();
        _database = database;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshProductsAsync();
        await RefreshDashboardAsync();
        await RefreshCustomersAsync();
        await RefreshSalesCategoriesAsync();
        UpdateCart();
    }

    private async Task RefreshCustomersAsync()
    {
        try
        {
            var clients = await _database.GetCustomersAsync();
            CreditCustomerPicker.ItemDisplayBinding = new Binding(nameof(Customer.Name));
            CreditCustomerPicker.ItemsSource = clients;
        }
        catch (Exception ex) { await DisplayAlert("خطا در فهرست مشتریان", ex.Message, "باشه"); }
    }

    private async Task RefreshSalesCategoriesAsync()
    {
        var previous=SalesCategoryFilter.SelectedItem?.ToString();
        var items=new List<string>{"همه دسته‌ها"};
        items.AddRange((await _database.GetCategoriesAsync()).Select(x=>x.Name));
        _loadingSalesCategories=true;
        SalesCategoryFilter.ItemsSource=items;
        SalesCategoryFilter.SelectedItem=items.FirstOrDefault(x=>x==previous)??"همه دسته‌ها";
        _loadingSalesCategories=false;
        await RefreshProductsAsync();
    }
    private async void OnSalesCategoryChanged(object sender,EventArgs e)
    {
        if(!_loadingSalesCategories)await RefreshProductsAsync();
    }
    private async Task RefreshProductsAsync()
    {
        try
        {
            var products = await _database.GetProductsAsync(SearchBox.Text);
            var category=SalesCategoryFilter.SelectedItem?.ToString();
            if(category is not null and not "همه دسته‌ها") products=products.Where(p=>p.Category==category).ToList();
            ProductsView.ItemsSource = products;
            CountLabel.Text = $"{ToPersianDigits(products.Count.ToString(CultureInfo.InvariantCulture))} کالا";
        }
        catch (Exception ex)
        {
            await DisplayAlert("خطا", ex.Message, "باشه");
        }
    }

    private async Task RefreshDashboardAsync()
    {
        try
        {
            var today = DateTime.Today;
            var summary = await _database.GetSummaryAsync(today, today.AddDays(1));
            TodaySalesLabel.Text = Money.Format(summary.Sales);
            TodayProfitLabel.Text = Money.Format(summary.GrossProfit);
            TodayInvoicesLabel.Text = ToPersianDigits(summary.InvoiceCount.ToString(CultureInfo.InvariantCulture));
            RecentSalesView.ItemsSource = await _database.GetRecentSalesAsync(50);
            var payments = await _database.GetPaymentSummaryAsync(today, today.AddDays(1));
            PaymentSummaryLabel.Text = $"دریافتی پوز: {Money.Format(payments.Pos)} | نقدی: {Money.Format(payments.Cash)} | نسیه: {Money.Format(payments.Credit)} | وصول‌شده: {Money.Format(payments.Received)}";
        }
        catch (Exception ex)
        {
            await DisplayAlert("خطا در بروزرسانی داشبورد", ex.Message, "باشه");
        }
    }

    private async Task<string?> ScanCodeAsync(bool numericOnly = true)
    {
#if ANDROID
        try
        {
            var permission = await Permissions.RequestAsync<Permissions.Camera>();
            if (permission != PermissionStatus.Granted)
            {
                await DisplayAlert("دسترسی دوربین", "برای اسکن کد، دسترسی دوربین را در تنظیمات گوشی فعال کنید.", "باشه");
                return null;
            }
            var scanner = new BarcodeScannerPage(numericOnly);
            await Navigation.PushModalAsync(scanner);
            return await scanner.Result;
        }
        catch (Exception ex)
        {
            await DisplayAlert("خطا در اسکن", ex.Message, "باشه");
            return null;
        }
#else
        await DisplayAlert("اسکن دوربین", "اسکن با دوربین فعلاً فقط در نسخه اندروید فعال است. روی ویندوز کد را دستی وارد کنید.", "باشه");
        return null;
#endif
    }

    private async void OnScanSearchClicked(object sender, EventArgs e)
    {
        var code = await ScanCodeAsync();
        if (string.IsNullOrWhiteSpace(code))
        {
            var fallback = await DisplayActionSheet("بارکد خوانده نشد. روش جایگزین را انتخاب کنید.", "انصراف", null, "ورود دستی کد یا نام کالا", "تلاش مجدد اسکن");
            if (fallback == "تلاش مجدد اسکن") { OnScanSearchClicked(sender, e); return; }
            if (fallback == "ورود دستی کد یا نام کالا") SearchBox.Focus();
            return;
        }
        SearchBox.Text = code;
        var product = await _database.FindProductAsync(code);
        if (product == null)
            await DisplayAlert("کالا پیدا نشد", "با جستجوی دستی نام یا کد کالا را بررسی کنید.", "باشه");
        else
            await AddToCartAsync(product);
    }

    private async void OnSearchChanged(object sender, TextChangedEventArgs e) => await RefreshProductsAsync();

    private async void OnOpenInventoryClicked(object sender, EventArgs e)
    {
        if (Application.Current?.MainPage is AppTabsPage tabs)
            tabs.CurrentPage = tabs.Children[1];
        else
            await Navigation.PushAsync(new InventoryEntryPage(_database));
    }

    private async void OnOpenDebtorsClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new CustomersPage(_database));
    }

    private async void OnSettingsClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new SettingsPage(_database, this));
    }

    private async void OnBackupPageClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new BackupPage(_database));
    }

    private void OnManualSearchClicked(object sender, EventArgs e)
    {
        SearchBox.Focus();
    }

    private async void OnSellClicked(object sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: Product product })
            await AddToCartAsync(product);
    }

    private async Task AddToCartAsync(Product product)
    {
        var existing = _cart.FirstOrDefault(x => x.ProductId == product.Id);
        var inCart = existing?.Quantity ?? 0;
        var remaining = product.StockQuantity - inCart;
        if (remaining <= 0)
        {
            await DisplayAlert("موجودی ناکافی", "تمام موجودی این کالا در سبد است یا موجودی انبار صفر است.", "باشه");
            return;
        }
        var text = await DisplayPromptAsync("افزودن به سبد", $"کالا: {product.Name}\\nقیمت: {Money.Format(product.SellingPrice)}\\nموجودی قابل افزودن: {remaining}", "افزودن", "لغو", initialValue: "1", keyboard: Keyboard.Numeric);
        if (text is null) return;
        if (!TryInt(text, out var quantity) || quantity <= 0 || quantity > remaining)
        {
            await DisplayAlert("تعداد نامعتبر", $"تعداد باید بین ۱ و {remaining} باشد.", "باشه");
            return;
        }
        if (existing is null)
            _cart.Add(new CartLine { ProductId = product.Id, Name = product.Name, Quantity = quantity, UnitPrice = product.SellingPrice });
        else existing.Quantity += quantity;
        UpdateCart();
    }

    private void UpdateCart()
    {
        CartView.ItemsSource = null;
        CartView.ItemsSource = _cart.ToList();
        CartTotalLabel.Text = $"{ToPersianDigits(_cart.Sum(x => x.Quantity).ToString())} قلم • {Money.Format(_cart.Sum(x => x.Total))}";
    }

    private void OnRemoveCartClicked(object sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: CartLine line })
        {
            _cart.Remove(line);
            UpdateCart();
        }
    }

    private async void OnCheckoutClicked(object sender, EventArgs e)
    {
        if (_cart.Count == 0)
        {
            await DisplayAlert("سبد خالی", "ابتدا کالا به سبد اضافه کنید.", "باشه");
            return;
        }
        var total = _cart.Sum(x => x.Total);
        var paymentMethod = PaymentPicker.SelectedIndex switch { 0 => "POS", 1 => "Cash", 2 => "Credit", _ => "" };
        if (string.IsNullOrEmpty(paymentMethod)) { await DisplayAlert("روش پرداخت", "روش پرداخت را انتخاب کنید.", "باشه"); return; }
        var selectedCustomer = CreditCustomerPicker.SelectedItem as Customer;
        if (paymentMethod == "Credit" && selectedCustomer is null)
        {
            await DisplayAlert("انتخاب مشتری", "برای ثبت فروش نسیه، ابتدا مشخصات مشتری را در بخش بدهکاران ثبت و سپس او را انتخاب کنید.", "باشه");
            return;
        }
        var methodTitle = paymentMethod == "POS" ? "کارت‌خوان" : paymentMethod == "Cash" ? "نقدی" : "نسیه";
        var confirm = await DisplayAlert("اتمام خرید", $"ثبت {_cart.Sum(x => x.Quantity)} قلم به مبلغ {Money.Format(total)} با روش {methodTitle}؟", "ثبت فاکتور", "انصراف");
        if (!confirm) return;
        try
        {
            var sale = await _database.CompleteCartAsync(_cart.ToList(), paymentMethod, paymentMethod == "Credit" ? selectedCustomer?.Id : null);
            _ = new ZarrIntegrationService(_database).TrySyncPendingSalesOnlyAsync();
            _cart.Clear();
            UpdateCart();
            await RefreshProductsAsync();
            await RefreshDashboardAsync();
            await Navigation.PushAsync(new InvoicePage(_database, sale));
        }
        catch (Exception ex) { await DisplayAlert("فاکتور ثبت نشد", ex.Message, "باشه"); }
    }

    private async void OnOpenInvoiceClicked(object sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: Sale sale })
            await Navigation.PushAsync(new InvoicePage(_database, sale));
    }

    private void OnGridViewClicked(object sender, EventArgs e) => ProductLayout.Span = 2;

    private void OnListViewClicked(object sender, EventArgs e) => ProductLayout.Span = 1;

    private async void OnTodayReportClicked(object sender, EventArgs e)
    {
        var start = DateTime.Today;
        await ShowReportAsync(start, start.AddDays(1), "امروز");
    }

    private async void OnMonthReportClicked(object sender, EventArgs e)
    {
        var start = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        await ShowReportAsync(start, start.AddMonths(1), "این ماه");
    }

    private async void OnYearReportClicked(object sender, EventArgs e)
    {
        var start = new DateTime(DateTime.Today.Year, 1, 1);
        await ShowReportAsync(start, start.AddYears(1), "امسال");
    }

    private async Task ShowReportAsync(DateTime from, DateTime to, string title)
    {
        try
        {
            var summary = await _database.GetSummaryAsync(from, to);
            var payments = await _database.GetPaymentSummaryAsync(from, to);
            var operatingExpenses = await _database.GetExpensesTotalAsync(from, to);
            ReportLabel.Text = $"{title}\nفروش: {Money.Format(summary.Sales)}\nبهای تمام‌شده: {Money.Format(summary.Cost)}\nسود ناخالص: {Money.Format(summary.GrossProfit)}\nهزینه‌های ثبت‌شده: {Money.Format(operatingExpenses)}\nمازاد پس از هزینه‌های ثبت‌شده: {Money.Format(summary.GrossProfit-operatingExpenses)}\nتعداد فاکتور: {ToPersianDigits(summary.InvoiceCount.ToString(CultureInfo.InvariantCulture))}\nپوز: {Money.Format(payments.Pos)}\nنقدی: {Money.Format(payments.Cash)}\nنسیه (طلب فروشگاه): {Money.Format(payments.Credit)}\nمجموع وجه دریافت‌شده: {Money.Format(payments.Received)}";
        }
        catch (Exception ex)
        {
            await DisplayAlert("خطا در گزارش", ex.Message, "باشه");
        }
    }

    private async void OnVoiceCommandClicked(object sender, EventArgs e)
    {
        try
        {
            SmartAssistantStatus.Text = "در حال دریافت فرمان گفتاری...";
            var recognized = await VoiceInput.RecognizePersianAsync();
            if (string.IsNullOrWhiteSpace(recognized))
            {
                SmartAssistantStatus.Text = "فرمان گفتاری دریافت نشد.";
                return;
            }
            SmartCommandEntry.Text = recognized;
            SmartAssistantStatus.Text = "متن تشخیص‌داده‌شده: " + recognized;
            // The user reviews the recognized phrase before taking any financial action.
        }
        catch(Exception ex)
        {
            SmartAssistantStatus.Text = "تشخیص صدا در دسترس نیست؛ از فرمان متنی استفاده کنید.";
            await DisplayAlert("گفتار فارسی", ex.Message, "باشه");
        }
    }

    private async void OnExecuteSmartCommandClicked(object sender, EventArgs e)
    {
        var text=SmartCommandEntry.Text?.Trim();
        if(string.IsNullOrWhiteSpace(text))
        {
            await DisplayAlert("دستیار فروش","ابتدا یک فرمان وارد کنید.","باشه");
            return;
        }
        try
        {
            // Multiple product descriptions can be given in one invoice command.
            var normalized = SmartCommandParser.Normalize(text);
            if((normalized.StartsWith("فاکتور ") || normalized.StartsWith("بفروش ")) &&
                normalized.Contains(" و "))
            {
                var offset=normalized.StartsWith("فاکتور ") ? 7 : 6;
                var parts=normalized[offset..].Split(" و ",StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if(parts.Length>1 && parts.Length<=12)
                {
                    foreach(var item in parts)
                    {
                        var piece=SmartCommandParser.Parse(item);
                        if(piece.Kind!=SmartCommandKind.AddToCart || !await AddSmartProductAsync(piece.Query,piece.Quantity))
                        {
                            SmartAssistantStatus.Text="برخی کالاها ثبت نشدند؛ سبد را بررسی کنید.";
                            return;
                        }
                    }
                    SmartAssistantStatus.Text="کالاهای گفته‌شده به سبد اضافه شدند؛ فاکتور را بررسی و تأیید کنید.";
                    return;
                }
            }
            var command=SmartCommandParser.Parse(text);
            switch(command.Kind)
            {
                case SmartCommandKind.AddToCart:
                    if(await AddSmartProductAsync(command.Query,command.Quantity))
                        SmartAssistantStatus.Text="کالا به سبد اضافه شد. ثبت نهایی فروش تنها با تأیید شما انجام می‌شود.";
                    break;
                case SmartCommandKind.Price:
                case SmartCommandKind.Stock:
                {
                    var product=await MatchProductAsync(command.Query);
                    if(product is null) return;
                    SmartAssistantStatus.Text=command.Kind==SmartCommandKind.Price
                        ? $"{product.Name}: {Money.Format(product.SellingPrice)}"
                        : $"{product.Name}: {product.StockQuantity} عدد موجود است.";
                    break;
                }
                case SmartCommandKind.Debt:
                {
                    var debtors=await _database.GetDebtorBalancesAsync();
                    var candidate=debtors.Where(x=>SmartCommandParser.Normalize(x.Customer.Name)
                        .Contains(SmartCommandParser.Normalize(command.Query),StringComparison.OrdinalIgnoreCase)).ToList();
                    SmartAssistantStatus.Text=candidate.Count==0 ? "بدهی ثبت‌شده‌ای برای این نام پیدا نشد."
                        : string.Join(" | ",candidate.Take(4).Select(x=>$"{x.Customer.Name}: {Money.Format(x.Balance)}"));
                    break;
                }
                case SmartCommandKind.Expense:
                {
                    if(command.Amount<=0) throw new InvalidOperationException("مثال: هزینه ۲۵۰۰۰۰ خرید کارتن");
                    var amount=Money.ToStored(command.Amount);
                    var approved=await DisplayAlert("تأیید هزینه",
                        $"هزینه {Money.Format(amount)}\n{command.Query}", "ثبت هزینه","انصراف");
                    if(!approved)return;
                    await _database.AddExpenseAsync(amount,command.Query);
                    SmartAssistantStatus.Text="هزینه در دفتر محلی ثبت شد.";
                    break;
                }
                case SmartCommandKind.Reminder:
                {
                    var description=command.Query;
                    var tomorrow=description.StartsWith("فردا ");
                    if(tomorrow)description=description[5..].Trim();
                    if(string.IsNullOrWhiteSpace(description))throw new InvalidOperationException("متن یادآوری را وارد کنید.");
                    var due=tomorrow?DateTime.Today.AddDays(1).AddHours(9):DateTime.Now.AddHours(1);
                    var ok=await DisplayAlert("ثبت یادآوری",
                        $"{description}\nزمان: {due:yyyy/MM/dd HH:mm}", "ثبت","انصراف");
                    if(!ok)return;
                    await _database.AddReminderAsync(description,due);
                    SmartAssistantStatus.Text="یادآوری ذخیره شد (فعلاً بدون اعلان سیستم).";
                    break;
                }
                default:
                    SmartAssistantStatus.Text="فرمان شناسایی نشد. از مثال‌های بالای کادر استفاده کنید.";
                    break;
            }
        }
        catch(Exception ex){await DisplayAlert("دستیار فروش",ex.Message,"باشه");}
    }

    private async Task<Product?> MatchProductAsync(string query)
    {
        if(string.IsNullOrWhiteSpace(query))return null;
        var normalized=SmartCommandParser.Normalize(query);
        var products=await _database.GetProductsAsync();
        var matches=products.Where(p=>
            SmartCommandParser.Normalize(p.Name).Contains(normalized,StringComparison.OrdinalIgnoreCase)
            || string.Equals(p.Barcode,query,StringComparison.OrdinalIgnoreCase)
            || string.Equals(p.Sku,query,StringComparison.OrdinalIgnoreCase)).ToList();
        if(matches.Count==0)
        {
            SmartAssistantStatus.Text="کالایی با این نام یا کد پیدا نشد: "+query;
            return null;
        }
        if(matches.Count==1)return matches[0];
        var choices=matches.Take(8).Select(x=>x.Name+" | "+x.Sku).ToArray();
        var selected=await DisplayActionSheet("کدام کالا؟","انصراف",null,choices);
        return matches.Take(8).FirstOrDefault(x=>x.Name+" | "+x.Sku==selected);
    }

    private async Task<bool> AddSmartProductAsync(string query,int quantity)
    {
        var product=await MatchProductAsync(query);
        if(product is null)return false;
        var current=_cart.FirstOrDefault(x=>x.ProductId==product.Id);
        var existing=current?.Quantity??0;
        if(quantity<=0 || product.StockQuantity-existing<quantity)
        {
            SmartAssistantStatus.Text=$"موجودی {product.Name} کافی نیست؛ موجودی قابل افزودن: {Math.Max(0,product.StockQuantity-existing)}";
            return false;
        }
        if(current is null)_cart.Add(new CartLine
        {
            ProductId=product.Id,Name=product.Name,Quantity=quantity,UnitPrice=product.SellingPrice
        });
        else current.Quantity+=quantity;
        UpdateCart();
        return true;
    }

    private async void OnOpenAssistantOverviewClicked(object sender, EventArgs e)
    {
        try
        {
            var due=await _database.GetPendingRemindersAsync();
            var today=DateTime.Today;
            var expenses=await _database.GetExpensesTotalAsync(today,today.AddDays(1));
            var summary=$"هزینه امروز: {Money.Format(expenses)}\n\n"
                +(due.Count==0?"یادآوری فعالی وجود ندارد.":string.Join("\n",due.Take(12)
                    .Select(x=>$"{x.Id}. {x.Description} — {x.DueUtc.ToLocalTime():yyyy/MM/dd HH:mm}")));
            if(due.Count==0)
            {
                await DisplayAlert("دفتر دستیار",summary,"باشه");
                return;
            }
            var chosen=await DisplayActionSheet("هزینه و یادآوری‌ها\n"+summary,"بستن",null,
                due.Take(8).Select(x=>$"انجام شد: {x.Id} - {x.Description}").ToArray());
            var item=due.Take(8).FirstOrDefault(x=>$"انجام شد: {x.Id} - {x.Description}"==chosen);
            if(item is not null)
            {
                await _database.CompleteReminderAsync(item.Id);
                SmartAssistantStatus.Text="یادآوری انجام‌شده علامت‌گذاری شد.";
            }
        }
        catch(Exception ex){await DisplayAlert("دفتر دستیار",ex.Message,"باشه");}
    }

    private static string NormalizeDigits(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;

        var builder = new StringBuilder(value.Length);
        foreach (var character in value.Trim())
        {
            builder.Append(character switch
            {
                >= '۰' and <= '۹' => (char)('0' + character - '۰'),
                >= '٠' and <= '٩' => (char)('0' + character - '٠'),
                '٬' => ',',
                '٫' => '.',
                _ => character
            });
        }
        return builder.ToString();
    }

    private static string ToPersianDigits(string value) =>
        value.Replace('0', '۰').Replace('1', '۱').Replace('2', '۲').Replace('3', '۳')
             .Replace('4', '۴').Replace('5', '۵').Replace('6', '۶').Replace('7', '۷')
             .Replace('8', '۸').Replace('9', '۹');

    private static bool TryInt(string? value, out int result)
    {
        var normalized = NormalizeDigits(value);
        return int.TryParse(normalized, NumberStyles.Integer, CultureInfo.InvariantCulture, out result);
    }

    private static bool TryDecimal(string? value, out decimal result)
    {
        var normalized = NormalizeDigits(value);
        return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out result);
    }
}
