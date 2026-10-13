using AdvancedShoppingApp.Models;
using AdvancedShoppingApp.Services;
using System.Globalization;
using System.Text;

namespace AdvancedShoppingApp;

public partial class MainPage : ContentPage
{
    private readonly StoreDatabase _database;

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
    }

    private async Task RefreshProductsAsync()
    {
        try
        {
            var products = await _database.GetProductsAsync(SearchBox.Text);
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
            RecentSalesView.ItemsSource = await _database.GetRecentSalesAsync(10);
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
        if (string.IsNullOrWhiteSpace(code)) return;
        SearchBox.Text = code;
        var product = await _database.FindProductAsync(code);
        if (product == null)
            await DisplayAlert("کالا پیدا نشد", "این کد هنوز به هیچ کالایی اختصاص داده نشده است.", "باشه");
    }

    private async void OnScanBarcodeClicked(object sender, EventArgs e)
    {
        var code = await ScanCodeAsync();
        if (!string.IsNullOrWhiteSpace(code)) BarcodeEntry.Text = code;
    }

    private async void OnScanQrClicked(object sender, EventArgs e)
    {
        var code = await ScanCodeAsync(false);
        if (!string.IsNullOrWhiteSpace(code)) QrEntry.Text = code;
    }

    private async void OnSearchChanged(object sender, TextChangedEventArgs e) => await RefreshProductsAsync();

    private async void OnFocusNewProductClicked(object sender, EventArgs e)
    {
        await MainScroll.ScrollToAsync(ProductForm, ScrollToPosition.Start, true);
        NameEntry.Focus();
    }

    private async void OnSaveProductClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameEntry.Text))
        {
            await DisplayAlert("اطلاعات ناقص", "نام کالا را وارد کنید.", "باشه");
            NameEntry.Focus();
            return;
        }

        if (!TryInt(StockEntry.Text, out var stock) || stock < 0 ||
            !TryDecimal(CostEntry.Text, out var cost) || cost < 0 ||
            !TryDecimal(PriceEntry.Text, out var price) || price < 0)
        {
            await DisplayAlert("اطلاعات نامعتبر", "تعداد، قیمت پایه و قیمت فروش باید عدد معتبر و غیرمنفی باشند.", "باشه");
            return;
        }

        var sku = SkuEntry.Text?.Trim() ?? string.Empty;
        var barcode = BarcodeEntry.Text?.Trim() ?? string.Empty;
        var qrCode = QrEntry.Text?.Trim() ?? string.Empty;

        try
        {
            var existingProducts = await _database.GetProductsAsync();
            if ((!string.IsNullOrWhiteSpace(sku) && existingProducts.Any(p => string.Equals(p.Sku, sku, StringComparison.OrdinalIgnoreCase))) ||
                (!string.IsNullOrWhiteSpace(barcode) && existingProducts.Any(p => string.Equals(p.Barcode, barcode, StringComparison.OrdinalIgnoreCase))) ||
                (!string.IsNullOrWhiteSpace(qrCode) && existingProducts.Any(p => string.Equals(p.QrCode, qrCode, StringComparison.OrdinalIgnoreCase))))
            {
                await DisplayAlert("کد تکراری", "کد داخلی، بارکد یا مقدار QR واردشده قبلاً برای کالای دیگری ثبت شده است.", "باشه");
                return;
            }

            var product = new Product
            {
                Name = NameEntry.Text.Trim(),
                Sku = sku,
                Barcode = barcode,
                QrCode = qrCode,
                StockQuantity = stock,
                UnitCost = cost,
                SellingPrice = price
            };

            await _database.SaveProductAsync(product);
            NameEntry.Text = string.Empty;
            SkuEntry.Text = string.Empty;
            BarcodeEntry.Text = string.Empty;
            QrEntry.Text = string.Empty;
            StockEntry.Text = string.Empty;
            CostEntry.Text = string.Empty;
            PriceEntry.Text = string.Empty;
            await RefreshProductsAsync();
            await DisplayAlert("ثبت شد", "کالا با موفقیت ذخیره شد.", "باشه");
        }
        catch (Exception ex)
        {
            await DisplayAlert("خطا در ذخیره", ex.Message, "باشه");
        }
    }

    private async void OnSellClicked(object sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: Product product }) return;

        if (product.StockQuantity <= 0)
        {
            await DisplayAlert("موجودی کافی نیست", "موجودی این کالا صفر است.", "باشه");
            return;
        }

        var quantityText = await DisplayPromptAsync("ثبت فروش", $"تعداد فروش «{product.Name}» (موجودی: {product.StockQuantity})", "ادامه", "لغو", keyboard: Keyboard.Numeric);
        if (string.IsNullOrWhiteSpace(quantityText)) return;
        if (!TryInt(quantityText, out var quantity) || quantity <= 0)
        {
            await DisplayAlert("خطا", "تعداد باید عدد صحیح مثبت باشد.", "باشه");
            return;
        }

        if (quantity > product.StockQuantity)
        {
            await DisplayAlert("موجودی ناکافی", $"حداکثر تعداد قابل فروش: {product.StockQuantity}", "باشه");
            return;
        }

        var priceText = await DisplayPromptAsync("قیمت نهایی", $"قیمت فروش هر واحد (پیش‌فرض {product.SellingPrice:N0})", "ثبت فروش", "لغو", initialValue: product.SellingPrice.ToString(CultureInfo.InvariantCulture), keyboard: Keyboard.Numeric);
        if (string.IsNullOrWhiteSpace(priceText)) return;
        if (!TryDecimal(priceText, out var price) || price < 0)
        {
            await DisplayAlert("خطا", "قیمت واردشده معتبر نیست.", "باشه");
            return;
        }

        try
        {
            var sale = await _database.CompleteSaleAsync(product, quantity, price);
            await RefreshProductsAsync();
            await RefreshDashboardAsync();
            await DisplayAlert("فاکتور ثبت شد", $"شماره: {sale.InvoiceNumber}\nمبلغ: {sale.TotalAmount:N0} تومان\nسود ناخالص: {sale.TotalAmount - sale.TotalCost:N0} تومان", "باشه");
        }
        catch (Exception ex)
        {
            await DisplayAlert("فروش ثبت نشد", ex.Message, "باشه");
        }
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
            ReportLabel.Text = $"{title}\nفروش: {summary.Sales:N0} تومان\nبهای تمام‌شده: {summary.Cost:N0} تومان\nسود ناخالص: {summary.GrossProfit:N0} تومان\nتعداد فاکتور: {ToPersianDigits(summary.InvoiceCount.ToString(CultureInfo.InvariantCulture))}";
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
