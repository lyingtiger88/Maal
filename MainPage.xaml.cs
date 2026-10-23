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
            TodaySalesLabel.Text = $"{summary.Sales:N0} تومان";
            TodayProfitLabel.Text = $"{summary.GrossProfit:N0} تومان";
            TodayInvoicesLabel.Text = ToPersianDigits(summary.InvoiceCount.ToString(CultureInfo.InvariantCulture));
            RecentSalesView.ItemsSource = await _database.GetRecentSalesAsync(50);
            var payments = await _database.GetPaymentSummaryAsync(today, today.AddDays(1));
            PaymentSummaryLabel.Text = $"دریافتی پوز: {payments.Pos:N0} | نقدی: {payments.Cash:N0} | نسیه: {payments.Credit:N0} | وصول‌شده: {payments.Received:N0} تومان";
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
        var text = await DisplayPromptAsync("افزودن به سبد", $"کالا: {product.Name}\\nقیمت: {product.SellingPrice:N0} تومان\\nموجودی قابل افزودن: {remaining}", "افزودن", "لغو", initialValue: "1", keyboard: Keyboard.Numeric);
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
        CartTotalLabel.Text = $"{ToPersianDigits(_cart.Sum(x => x.Quantity).ToString())} قلم • {_cart.Sum(x => x.Total):N0} تومان";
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
        var confirm = await DisplayAlert("اتمام خرید", $"ثبت {_cart.Sum(x => x.Quantity)} قلم به مبلغ {total:N0} تومان با روش {methodTitle}؟", "ثبت فاکتور", "انصراف");
        if (!confirm) return;
        try
        {
            var sale = await _database.CompleteCartAsync(_cart.ToList(), paymentMethod, paymentMethod == "Credit" ? selectedCustomer?.Id : null);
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
            ReportLabel.Text = $"{title}\nفروش: {summary.Sales:N0} تومان\nبهای تمام‌شده: {summary.Cost:N0} تومان\nسود ناخالص: {summary.GrossProfit:N0} تومان\nتعداد فاکتور: {ToPersianDigits(summary.InvoiceCount.ToString(CultureInfo.InvariantCulture))}\\nپوز: {payments.Pos:N0} تومان\\nنقدی: {payments.Cash:N0} تومان\\nنسیه (طلب فروشگاه): {payments.Credit:N0} تومان\\nمجموع وجه دریافت‌شده: {payments.Received:N0} تومان";
        }
        catch (Exception ex)
        {
            await DisplayAlert("خطا در گزارش", ex.Message, "باشه");
        }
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
