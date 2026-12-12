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
    private Product? _editingProduct;
    private string _selectedImageFileName = "";
    private bool _manualCategoryChoice;
    public InventoryEntryPage(StoreDatabase database)
    {
        InitializeComponent();
        _database = database;
        FormGrid.SizeChanged += OnFormGridSizeChanged;
        NameEntry.TextChanged += OnProductNameChanged;
        ProductIconEntry.TextChanged += (_, e) => ProductIconPreview.Text =
            string.IsNullOrWhiteSpace(e.NewTextValue) ? "📦" : e.NewTextValue;
        CategoryPicker.SelectedIndexChanged += (_, _) => { if (CategoryPicker.IsFocused) _manualCategoryChoice = true; };
    }
    private bool _compactFormLayout;

    private void OnFormGridSizeChanged(object? sender, EventArgs e)
    {
        if (FormGrid.Width <= 0)
            return;

        var compact = FormGrid.Width < 760;
        if (compact == _compactFormLayout)
            return;

        _compactFormLayout = compact;
        FormGrid.ColumnDefinitions.Clear();
        FormGrid.RowDefinitions.Clear();

        if (compact)
        {
            FormGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            for (var row = 0; row < 5; row++)
                FormGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            SetFormCardPosition(ProductDetailsCard, 0, 0);
            SetFormCardPosition(ProductMediaCard, 1, 0);
            SetFormCardPosition(IdentifiersCard, 2, 0);
            SetFormCardPosition(PricingCard, 3, 0);
            SetFormCardPosition(SaveBar, 4, 0);
        }
        else
        {
            FormGrid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1.05, GridUnitType.Star)));
            FormGrid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1.75, GridUnitType.Star)));
            for (var row = 0; row < 3; row++)
                FormGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            SetFormCardPosition(ProductDetailsCard, 0, 0);
            SetFormCardPosition(ProductMediaCard, 0, 1);
            SetFormCardPosition(IdentifiersCard, 1, 0);
            SetFormCardPosition(PricingCard, 1, 1);
            SetFormCardPosition(SaveBar, 2, 0, 2);
        }
    }

    private static void SetFormCardPosition(View card, int row, int column, int columnSpan = 1)
    {
        Grid.SetRow(card, row);
        Grid.SetColumn(card, column);
        Grid.SetColumnSpan(card, columnSpan);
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
            var image = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "تصویر محصول را انتخاب کنید",
                FileTypes = FilePickerFileType.Images
            });
            if (image is null) return;
            var ext = Path.GetExtension(image.FileName).ToLowerInvariant();
            if (ext is not (".jpg" or ".jpeg" or ".png" or ".webp"))
            {
                await DisplayAlert("تصویر نامعتبر", "فرمت JPG، PNG یا WEBP انتخاب کنید.", "باشه");
                return;
            }
            var folder = Path.Combine(FileSystem.AppDataDirectory, "ProductImages");
            Directory.CreateDirectory(folder);
            var fileName = Guid.NewGuid().ToString("N") + ext;
            var destination = Path.Combine(folder, fileName);
            await using (var source = await image.OpenReadAsync())
            await using (var target = File.Create(destination))
            {
                await source.CopyToAsync(target);
            }
            _selectedImageFileName = fileName;
            UpdateMediaPreview();
        }
        catch (Exception ex) { await DisplayAlert("خطای تصویر", ex.Message, "باشه"); }
    }

    private void OnRemoveProductImageClicked(object sender, EventArgs e)
    {
        _selectedImageFileName = "";
        UpdateMediaPreview();
    }

    private void UpdateMediaPreview()
    {
        var path = Path.Combine(FileSystem.AppDataDirectory, "ProductImages",
            Path.GetFileName(_selectedImageFileName));
        var hasImage = !string.IsNullOrWhiteSpace(_selectedImageFileName) && File.Exists(path);
        ProductImagePreview.IsVisible = hasImage;
        ProductImagePreview.Source = hasImage ? ImageSource.FromFile(path) : null;
        ProductIconPreview.IsVisible = !hasImage;
    }

    private async void OnEditExistingProductClicked(object sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not Product product) return;
        _editingProduct = product;
        _manualCategoryChoice = true;
        NameEntry.Text = product.Name;
        SkuEntry.Text = product.Sku;
        BarcodeEntry.Text = product.Barcode;
        QrEntry.Text = product.QrCode;
        StockEntry.Text = product.StockQuantity.ToString(CultureInfo.InvariantCulture);
        CostEntry.Text = Money.Display(product.UnitCost).ToString(CultureInfo.InvariantCulture);
        PriceEntry.Text = Money.Display(product.SellingPrice).ToString(CultureInfo.InvariantCulture);
        CategoryPicker.SelectedItem = (CategoryPicker.ItemsSource as IEnumerable<ProductCategory>)?
            .FirstOrDefault(x => x.Name == product.Category);
        ProductIconEntry.Text = product.IconGlyph;
        _selectedImageFileName = product.ImageFileName;
        UpdateMediaPreview();
        ProductFormTitle.Text = "ویرایش کالا و تصویر";
        SaveProductButton.Text = "ثبت تغییرات";
        CancelProductEditButton.IsVisible = true;
        ShowPanel("form");
        await DisplayAlert("ویرایش کالا", "اطلاعات و تصویر محصول را ویرایش و سپس ثبت تغییرات را انتخاب کنید.", "باشه");
    }

    private void OnCancelProductEditClicked(object sender, EventArgs e) => ResetProductEditor();

    private void ResetProductEditor()
    {
        _editingProduct = null;
        _manualCategoryChoice = false;
        _selectedImageFileName = "";
        NameEntry.Text = SkuEntry.Text = BarcodeEntry.Text = QrEntry.Text = "";
        StockEntry.Text = CostEntry.Text = PriceEntry.Text = "";
        ProductIconEntry.Text = "📦";
        CategoryPicker.SelectedItem = null;
        UpdateMediaPreview();
        ProductFormTitle.Text = "ثبت کالای جدید";
        SaveProductButton.Text = "ذخیره کالا";
        CancelProductEditButton.IsVisible = false;
        CategorySuggestionLabel.Text = "با وارد کردن نام کالا، دسته پیشنهادی نمایش داده می‌شود.";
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
            if ((!string.IsNullOrWhiteSpace(sku) && existingProducts.Any(p => p.Id != _editingProduct?.Id && string.Equals(p.Sku, sku, StringComparison.OrdinalIgnoreCase))) ||
                (!string.IsNullOrWhiteSpace(barcode) && existingProducts.Any(p => p.Id != _editingProduct?.Id && string.Equals(p.Barcode, barcode, StringComparison.OrdinalIgnoreCase))) ||
                (!string.IsNullOrWhiteSpace(qrCode) && existingProducts.Any(p => p.Id != _editingProduct?.Id && string.Equals(p.QrCode, qrCode, StringComparison.OrdinalIgnoreCase))))
            {
                await DisplayAlert("کد تکراری", "کد داخلی، بارکد یا مقدار QR واردشده قبلاً برای کالای دیگری ثبت شده است.", "باشه");
                return;
            }

            var product = new Product
            {
                Id = _editingProduct?.Id ?? 0,
                CreatedAtUtc = _editingProduct?.CreatedAtUtc ?? DateTime.UtcNow,
                Name = NameEntry.Text.Trim(),
                Sku = sku,
                Barcode = barcode,
                QrCode = qrCode,
                StockQuantity = stock,
                UnitCost = Money.ToStored(cost),
                SellingPrice = Money.ToStored(price),
                Category = (CategoryPicker.SelectedItem as ProductCategory)?.Name ?? "",
                ImageFileName = _selectedImageFileName,
                IconGlyph = string.IsNullOrWhiteSpace(ProductIconEntry.Text) ? "📦" : ProductIconEntry.Text.Trim()
            };

            await _database.SaveProductAsync(product);
            ResetProductEditor();
            await RefreshInventoryAsync();
            await DisplayAlert("ثبت شد", "اطلاعات و تصویر کالا ذخیره شد.", "باشه");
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
        if (!_manualCategoryChoice && CategoryPicker.ItemsSource is IEnumerable<ProductCategory> categories)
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
