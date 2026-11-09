using AdvancedShoppingApp.Models;
using AdvancedShoppingApp.Services;
using System.Globalization;
using System.Text;

namespace AdvancedShoppingApp;

public partial class InventoryEntryPage : ContentPage
{
    private readonly StoreDatabase _database;
    private Product? _selectedProduct;
    private List<Product> _inventory = new();
    private string _pendingProductImagePath = string.Empty;
    public InventoryEntryPage(StoreDatabase database)
    {
        InitializeComponent();
        _database = database;
        NameEntry.TextChanged += OnProductNameChanged;
        ProductIconEntry.TextChanged += (_,e) => ProductIconPreview.Text = string.IsNullOrWhiteSpace(e.NewTextValue) ? "📦" : e.NewTextValue;
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshInventoryAsync();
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
    private async void OnPickProductImageClicked(object sender, EventArgs e)
    {
        try
        {
            var file = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "انتخاب تصویر کالا",
                FileTypes = FilePickerFileType.Images
            });
            if (file is null) return;
            var folder = Path.Combine(FileSystem.AppDataDirectory, "ProductImages");
            Directory.CreateDirectory(folder);
            var extension = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(extension)) extension = ".jpg";
            var destination = Path.Combine(folder, Guid.NewGuid().ToString("N") + extension);
            await using var input = await file.OpenReadAsync();
            await using var output = File.Create(destination);
            await input.CopyToAsync(output);
            _pendingProductImagePath = destination;
            ProductImagePreview.Source = ImageSource.FromFile(destination);
            ProductIconPreview.IsVisible = false;
        }
        catch (Exception ex) { await DisplayAlert("تصویر کالا", "انتخاب یا ذخیره تصویر انجام نشد: " + ex.Message, "باشه"); }
    }

    private void OnRemoveProductImageClicked(object sender, EventArgs e)
    {
        _pendingProductImagePath = string.Empty;
        ProductImagePreview.Source = null;
        ProductIconPreview.IsVisible = true;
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
                UnitCost = Money.ToStored(cost),
                SellingPrice = Money.ToStored(price),
                Category = (CategoryPicker.SelectedItem as ProductCategory)?.Name ?? "",
                ImagePath = _pendingProductImagePath,
                IconGlyph = string.IsNullOrWhiteSpace(ProductIconEntry.Text) ? "📦" : ProductIconEntry.Text.Trim()
            };

            await _database.SaveProductAsync(product);
            NameEntry.Text = string.Empty;
            _pendingProductImagePath = string.Empty;
            ProductImagePreview.Source = null;
            ProductIconEntry.Text = "📦";
            ProductIconPreview.IsVisible = true;
            CategoryPicker.SelectedItem = null;
            CategorySuggestionLabel.Text = "با وارد کردن نام کالا، دسته پیشنهادی نمایش داده می‌شود.";
            SkuEntry.Text = string.Empty;
            BarcodeEntry.Text = string.Empty;
            QrEntry.Text = string.Empty;
            StockEntry.Text = string.Empty;
            CostEntry.Text = string.Empty;
            PriceEntry.Text = string.Empty;
            await RefreshInventoryAsync();
            await DisplayAlert("ثبت شد", "کالا با موفقیت ذخیره شد.", "باشه");
        }
        catch (Exception ex)
        {
            await DisplayAlert("خطا در ذخیره", ex.Message, "باشه");
        }
    }



    private void ShowPanel(string panel)
    {
        ProductForm.IsVisible = panel=="form";
        InventoryPanel.IsVisible = panel=="stock";
    }
    private void OnShowForm(object sender,EventArgs e)=>ShowPanel("form");
    private void OnShowInventory(object sender,EventArgs e)=>ShowPanel("stock");
    private void OnProductNameChanged(object? sender, TextChangedEventArgs e)
    {
        var suggestion=ProductCategorySuggester.Suggest(e.NewTextValue);
        if(string.IsNullOrWhiteSpace(suggestion))
        {
            CategorySuggestionLabel.Text="دسته‌بندی پیشنهادی: موردی شناسایی نشد؛ می‌توانید دستی انتخاب کنید.";
            return;
        }
        CategorySuggestionLabel.Text=$"دسته‌بندی پیشنهادی: {suggestion}";
        if(CategoryPicker.ItemsSource is IEnumerable<ProductCategory> categories)
        {
            var match=categories.FirstOrDefault(x=>string.Equals(x.Name,suggestion,StringComparison.OrdinalIgnoreCase));
            if(match is not null) CategoryPicker.SelectedItem=match;
        }
    }

    private async Task RefreshInventoryAsync()
    {
        _inventory=await _database.GetProductsAsync();
        var categories=await _database.GetCategoriesAsync();
        CategoryPicker.ItemsSource=null; CategoryPicker.ItemDisplayBinding=new Binding("Name"); CategoryPicker.ItemsSource=categories;
        var oldFilter=InventoryCategoryFilter.SelectedItem?.ToString();
        InventoryCategoryFilter.ItemsSource=null;
        InventoryCategoryFilter.ItemsSource=new List<string>{"همه دسته‌ها"}.Concat(categories.Select(x=>x.Name)).ToList();
        InventoryCategoryFilter.SelectedItem=InventoryCategoryFilter.ItemsSource.Cast<string>().FirstOrDefault(x=>x==oldFilter) ?? "همه دسته‌ها";
        FilterInventory();
    }
    private void FilterInventory()
    {
        var term=InventorySearch.Text?.Trim()??"";
        var category=InventoryCategoryFilter.SelectedItem?.ToString();
        InventoryList.ItemsSource=_inventory.Where(p=>
            (category is null or "همه دسته‌ها" || p.Category==category) &&
            (term.Length==0 || p.Name.Contains(term,StringComparison.OrdinalIgnoreCase) ||
             p.Sku.Contains(term,StringComparison.OrdinalIgnoreCase) ||
             p.Barcode.Contains(term,StringComparison.OrdinalIgnoreCase))).ToList();
    }
    private void OnInventorySearchChanged(object sender,TextChangedEventArgs e)=>FilterInventory();
    private void OnInventoryCategoryChanged(object sender,EventArgs e)=>FilterInventory();
    private async void OnInventorySelectionChanged(object sender,SelectionChangedEventArgs e)
    {
        _selectedProduct=e.CurrentSelection.FirstOrDefault() as Product;
        SelectedStockLabel.Text=_selectedProduct is null ? "کالا انتخاب نشده" :
            $"{_selectedProduct.Name} | موجودی: {_selectedProduct.StockQuantity}";
        await LoadMovementsAsync();
    }
    private async Task LoadMovementsAsync()
    {
        MovementHistory.Children.Clear();
        if(_selectedProduct is null)return;
        foreach(var m in await _database.GetStockMovementsAsync(_selectedProduct.Id))
            MovementHistory.Children.Add(new Label{
                Text=$"{m.CreatedUtc.ToLocalTime():yyyy/MM/dd HH:mm} | {m.Type} | {m.Quantity} | {m.Destination} | {m.Notes}",
                TextColor=Color.FromArgb("#425466")});
    }
    private async Task RecordAsync(string type)
    {
        if(_selectedProduct is null){await DisplayAlert("کالا","یک کالا انتخاب کنید.","باشه");return;}
        if(!TryInt(MovementQuantity.Text,out var quantity)||quantity<=0)
        {await DisplayAlert("تعداد","تعداد معتبر وارد کنید.","باشه");return;}
        var destination=MovementDestination.Text?.Trim()??"";
        if(type=="Transfer"&&destination.Length==0)
        {await DisplayAlert("مقصد","مقصد انتقال را وارد کنید.","باشه");return;}
        try{
            await _database.RecordStockMovementAsync(_selectedProduct.Id,type,quantity,destination,MovementNotes.Text??"");
            var productId=_selectedProduct.Id;
            MovementQuantity.Text=MovementDestination.Text=MovementNotes.Text="";
            await RefreshInventoryAsync();
            _selectedProduct=_inventory.FirstOrDefault(x=>x.Id==productId);
            SelectedStockLabel.Text=_selectedProduct is null?"":$"{_selectedProduct.Name} | موجودی: {_selectedProduct.StockQuantity}";
            await LoadMovementsAsync();
        }catch(Exception ex){await DisplayAlert("خطای ثبت عملیات",ex.Message,"باشه");}
    }
    private async void OnTransferClicked(object sender,EventArgs e)=>await RecordAsync("Transfer");
    private async void OnDamageClicked(object sender,EventArgs e)=>await RecordAsync("Damage");
    private async void OnReturnClicked(object sender,EventArgs e)=>await RecordAsync("Return");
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
