using AdvancedShoppingApp.Models;
using AdvancedShoppingApp.Services;
using System.Globalization;

namespace AdvancedShoppingApp;

public partial class MainPage : ContentPage
{
    private readonly StoreDatabase _database;
    private bool _listView;

    public MainPage(StoreDatabase database)
    {
        InitializeComponent();
        _database = database;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshProductsAsync();
    }

    private async Task RefreshProductsAsync()
    {
        try
        {
            var products = await _database.GetProductsAsync(SearchBox.Text);
            ProductsView.ItemsSource = products;
            CountLabel.Text = $"کالاها ({products.Count})";
        }
        catch (Exception ex)
        {
            await DisplayAlert("خطا", ex.Message, "باشه");
        }
    }

    private async void OnSearchChanged(object sender, TextChangedEventArgs e) => await RefreshProductsAsync();

    private async void OnSaveProductClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameEntry.Text))
        {
            await DisplayAlert("اطلاعات ناقص", "نام کالا را وارد کنید.", "باشه");
            return;
        }
        if (!TryInt(StockEntry.Text, out var stock) || stock < 0 ||
            !TryDecimal(CostEntry.Text, out var cost) || cost < 0 ||
            !TryDecimal(PriceEntry.Text, out var price) || price < 0)
        {
            await DisplayAlert("اطلاعات نامعتبر", "تعداد، قیمت پایه و قیمت فروش باید عدد معتبر و غیرمنفی باشند.", "باشه");
            return;
        }

        var product = new Product
        {
            Name = NameEntry.Text.Trim(),
            Sku = SkuEntry.Text?.Trim() ?? string.Empty,
            Barcode = BarcodeEntry.Text?.Trim() ?? string.Empty,
            QrCode = QrEntry.Text?.Trim() ?? string.Empty,
            StockQuantity = stock,
            UnitCost = cost,
            SellingPrice = price
        };

        try
        {
            await _database.SaveProductAsync(product);
            NameEntry.Text = SkuEntry.Text = BarcodeEntry.Text = QrEntry.Text = StockEntry.Text = CostEntry.Text = PriceEntry.Text = string.Empty;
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
        var quantityText = await DisplayPromptAsync("ثبت فروش", $"تعداد فروش «{product.Name}» (موجودی: {product.StockQuantity})", "ادامه", "لغو", keyboard: Keyboard.Numeric);
        if (string.IsNullOrWhiteSpace(quantityText)) return;
        if (!TryInt(quantityText, out var quantity) || quantity <= 0)
        {
            await DisplayAlert("خطا", "تعداد باید عدد صحیح مثبت باشد.", "باشه");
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
            await DisplayAlert("فاکتور ثبت شد", $"شماره: {sale.InvoiceNumber}\nمبلغ: {sale.TotalAmount:N0}\nسود ناخالص: {sale.TotalAmount - sale.TotalCost:N0}", "باشه");
        }
        catch (Exception ex)
        {
            await DisplayAlert("فروش ثبت نشد", ex.Message, "باشه");
        }
    }

    private void OnGridViewClicked(object sender, EventArgs e)
    {
        _listView = false;
        ProductLayout.Span = 2;
    }

    private void OnListViewClicked(object sender, EventArgs e)
    {
        _listView = true;
        ProductLayout.Span = 1;
    }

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
        var summary = await _database.GetSummaryAsync(from, to);
        ReportLabel.Text = $"{title}\nفروش: {summary.Sales:N0}\nبهای تمام‌شده: {summary.Cost:N0}\nسود ناخالص: {summary.GrossProfit:N0}\nتعداد فاکتور: {summary.InvoiceCount}";
    }

    private static bool TryInt(string? value, out int result) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result) ||
        int.TryParse(value, NumberStyles.Integer, CultureInfo.CurrentCulture, out result);

    private static bool TryDecimal(string? value, out decimal result) =>
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out result) ||
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.CurrentCulture, out result);
}