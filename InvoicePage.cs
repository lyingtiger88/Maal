using AdvancedShoppingApp.Models;
using AdvancedShoppingApp.Services;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Text;

namespace AdvancedShoppingApp;

public sealed class InvoicePage : ContentPage
{
    private readonly StoreDatabase _database;
    private readonly Sale _sale;
    private readonly VerticalStackLayout _items = new() { Spacing = 8 };
    private List<SaleItem> _lines = new();
    private readonly Label _status = new() { TextColor = Microsoft.Maui.Graphics.Color.FromArgb("#65758B"), FontSize = 12 };
    private byte[]? _pdf;

    public InvoicePage(StoreDatabase database, Sale sale)
    {
        _database = database;
        _sale = sale;
        Title = "فاکتور";
        FlowDirection = FlowDirection.RightToLeft;
        BackgroundColor = Microsoft.Maui.Graphics.Color.FromArgb("#F4F7FB");
        var pdfButton = ButtonFor("ذخیره PDF", "#2457C5");
        pdfButton.Clicked += async (_, _) => await SavePdfAsync(false);
        var imageButton = ButtonFor("ذخیره عکس", "#087F70");
        imageButton.Clicked += async (_, _) => await SaveImageAsync();
        var shareButton = ButtonFor("اشتراک‌گذاری", "#123D48");
        shareButton.Clicked += async (_, _) => await SavePdfAsync(true);
        var actions = new VerticalStackLayout { Spacing = 8, Children = { pdfButton, imageButton, shareButton, _status } };
        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16),
                Spacing = 12,
                Children =
                {
                    new Label { Text = "فاکتور فروش", TextColor = Microsoft.Maui.Graphics.Color.FromArgb("#172B4D"), FontSize = 25, FontAttributes = FontAttributes.Bold },
                    Row("شماره فاکتور", sale.InvoiceNumber),
                    Row("تاریخ", sale.SoldAtLocal.ToString("yyyy/MM/dd HH:mm")),
                    Row("روش پرداخت", sale.PaymentMethodTitle),
                    Row("نوع سفارش", sale.OrderTypeTitle),
                    Row("وضعیت تسویه", sale.PaymentMethod == "Credit" ? "نسیه - طلب فروشگاه" : "پرداخت‌شده"),
                    _items,
                    Row("جمع جزء", Money.Format(sale.TotalAmount - sale.TaxAmount + sale.DiscountAmount)),
                    Row("تخفیف", Money.Format(sale.DiscountAmount)),
                    Row("مالیات", Money.Format(sale.TaxAmount)),
                    Row("مبلغ نهایی", $"{Money.Format(sale.TotalAmount)}"),
                    actions
                }
            }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            _lines = await _database.GetSaleItemsAsync(_sale.Id);
            _items.Children.Clear();
            foreach (var line in _lines)
                _items.Children.Add(Row($"{line.ProductName} × {line.Quantity}", $"{Money.Format(line.LineTotal)}"));
        }
        catch (Exception ex) { _status.Text = ex.Message; }
    }

    private static View Row(string label, string value) => new VerticalStackLayout
    {
        Spacing = 3,
        Padding = new Thickness(9),
        BackgroundColor = Microsoft.Maui.Graphics.Colors.White,
        Children =
        {
            new Label { Text = label, TextColor = Microsoft.Maui.Graphics.Color.FromArgb("#172B4D"), FontSize = 14 },
            new Label { Text = value, TextColor = Microsoft.Maui.Graphics.Color.FromArgb("#087F70"), FontSize = 15, FontAttributes = FontAttributes.Bold }
        }
    };

    private static Button ButtonFor(string label, string color) => new()
    {
        Text = label,
        BackgroundColor = Microsoft.Maui.Graphics.Color.FromArgb(color),
        TextColor = Microsoft.Maui.Graphics.Colors.White
    };

    private async Task<byte[]> GeneratePdfAsync()
    {
        if (_lines.Count == 0) _lines = await _database.GetSaleItemsAsync(_sale.Id);
        QuestPDF.Settings.License = LicenseType.Community;
        // QuestPDF supports right-to-left text; system font availability varies by device.
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                page.DefaultTextStyle(x => x.FontSize(12));
                page.Content().Column(column =>
                {
                    column.Spacing(9);
                    column.Item().AlignRight().Text("فاکتور فروش").Bold().FontSize(20);
                    column.Item().AlignRight().Text($"شماره فاکتور: {_sale.InvoiceNumber}");
                    column.Item().AlignRight().Text($"تاریخ: {_sale.SoldAtLocal:yyyy/MM/dd HH:mm}");
                    column.Item().AlignRight().Text($"روش پرداخت: {_sale.PaymentMethodTitle}");
                    column.Item().AlignRight().Text($"نوع سفارش: {_sale.OrderTypeTitle}");
                    column.Item().AlignRight().Text(_sale.PaymentMethod == "Credit" ? "وضعیت: نسیه - طلب فروشگاه" : "وضعیت: پرداخت‌شده");
                    foreach (var line in _lines)
                        column.Item().AlignRight().Text($"{line.ProductName} - {line.Quantity} × {Money.Number(line.UnitPriceAtSale)} = {Money.Format(line.LineTotal)}");
                    column.Item().PaddingTop(8).AlignRight().Text($"جمع جزء: {Money.Format(_sale.TotalAmount - _sale.TaxAmount + _sale.DiscountAmount)}");
                    column.Item().AlignRight().Text($"تخفیف: {Money.Format(_sale.DiscountAmount)}");
                    column.Item().AlignRight().Text($"مالیات: {Money.Format(_sale.TaxAmount)}");
                    column.Item().PaddingTop(12).AlignRight().Text($"مبلغ نهایی: {Money.Format(_sale.TotalAmount)}").Bold();
                });
            });
        });
        return await Task.Run(document.GeneratePdf);
    }

    private async Task<string> WritePdfAsync()
    {
        _pdf ??= await GeneratePdfAsync();
        var folder = Path.Combine(FileSystem.AppDataDirectory, "Invoices");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, _sale.InvoiceNumber + ".pdf");
        await File.WriteAllBytesAsync(path, _pdf);
        return path;
    }

    private async Task SavePdfAsync(bool share)
    {
        try
        {
            var path = await WritePdfAsync();
            _status.Text = "PDF ذخیره شد: " + path;
            if (share)
                await Share.Default.RequestAsync(new ShareFileRequest("اشتراک‌گذاری فاکتور", new ShareFile(path)));
            else
                await Share.Default.RequestAsync(new ShareFileRequest("ذخیره یا ارسال PDF فاکتور", new ShareFile(path)));
        }
        catch (Exception ex) { await DisplayAlert("خطای PDF", ex.Message, "باشه"); }
    }

    private async Task SaveImageAsync()
    {
        try
        {
            // Captures the visible invoice screen, not a paginated full-length receipt.
            var shot = await Screenshot.Default.CaptureAsync();
            if (shot is null) throw new InvalidOperationException("امکان عکس‌برداری از صفحه وجود ندارد.");
            var folder = Path.Combine(FileSystem.AppDataDirectory, "Invoices");
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, _sale.InvoiceNumber + ".png");
            await using var source = await shot.OpenReadAsync();
            await using var destination = File.Create(path);
            await source.CopyToAsync(destination);
            _status.Text = "تصویر صفحه فاکتور ذخیره شد.";
            await Share.Default.RequestAsync(new ShareFileRequest("ذخیره تصویر فاکتور", new ShareFile(path)));
        }
        catch (Exception ex) { await DisplayAlert("خطای تصویر", ex.Message, "باشه"); }
    }
}
