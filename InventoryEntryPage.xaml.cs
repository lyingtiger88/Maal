using AdvancedShoppingApp.Models;
using AdvancedShoppingApp.Services;
using System.Globalization;
using System.Text;

namespace AdvancedShoppingApp;

public partial class InventoryEntryPage : ContentPage
{
    private readonly StoreDatabase _database;
    public InventoryEntryPage(StoreDatabase database)
    {
        InitializeComponent();
        _database = database;
    }
    private async Task<string?> ScanAsync(bool numericOnly)
    {
#if ANDROID
        var permission = await Permissions.RequestAsync<Permissions.Camera>();
        if (permission != PermissionStatus.Granted)
        {
            await DisplayAlert("مجوز دوربین", "برای اسکن، دسترسی دوربین را فعال کنید.", "باشه");
            return null;
        }
        var scanner = new BarcodeScannerPage(numericOnly);
        await Navigation.PushModalAsync(scanner);
        return await scanner.Result;
#else
        await DisplayAlert("دوربین", "در ویندوز کد را دستی وارد کنید.", "باشه");
        return null;
#endif
    }
    private async void OnScanBarcodeClicked(object sender, EventArgs e)
    {
        var code = await ScanAsync(true);
        if (!string.IsNullOrWhiteSpace(code)) BarcodeEntry.Text = code;
    }
    private async void OnScanQrClicked(object sender, EventArgs e)
    {
        var code = await ScanAsync(false);
        if (!string.IsNullOrWhiteSpace(code)) QrEntry.Text = code;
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
            await DisplayAlert("ثبت شد", "کالا با موفقیت ذخیره شد.", "باشه");
        }
        catch (Exception ex)
        {
            await DisplayAlert("خطا در ذخیره", ex.Message, "باشه");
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
