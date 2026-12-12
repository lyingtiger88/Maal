using AdvancedShoppingApp.Models;
using AdvancedShoppingApp.Services;
using Microsoft.Maui.Controls.Shapes;
using System.Globalization;

namespace AdvancedShoppingApp;

public sealed class SettingsPage : ContentPage
{
    private readonly StoreDatabase _db;
    private readonly MainPage _sales;
    private readonly ZarrIntegrationService _zarrIntegration;

    private readonly Entry _storeName = new() { Placeholder = "نام فروشگاه" };
    private readonly Entry _cashierName = new() { Placeholder = "نام صندوقدار (اختیاری)" };
    private readonly Entry _cashierShift = new() { Placeholder = "شماره صندوق / عنوان شیفت" };
    private readonly Entry _taxRate = new() { Placeholder = "نرخ مالیات (درصد)", Text = "0", Keyboard = Keyboard.Numeric };
    private readonly Picker _currency = new() { Title = "واحد پول" };
    private readonly Picker _theme = new() { Title = "ظاهر برنامه" };
    private readonly Label _settingsStatus = new() { FontSize = 11, TextColor = Color.FromArgb("#087F70") };
    private readonly Entry _zarrApiUrl = new() { Placeholder = "https://zarr.example.com", Keyboard = Keyboard.Url };
    private readonly Entry _zarrToken = new() { Placeholder = "zarr_int_... (کلید در SecureStorage ذخیره می‌شود)", IsPassword = true };
    private readonly Label _zarrIntegrationStatus = new() { FontSize = 11, TextColor = Color.FromArgb("#087F70") };
    private readonly Label _zarrSnapshotSummary = new() { FontSize = 11, TextColor = Color.FromArgb("#64748B") };
    private readonly VerticalStackLayout _zarrProductMappingList = new() { Spacing = 8 };

    private readonly Entry _newCategoryName = new() { Placeholder = "نام دسته‌بندی جدید" };
    private readonly VerticalStackLayout _categoryList = new() { Spacing = 7 };
    private readonly Label _categoryStatus = new() { FontSize = 11, TextColor = Color.FromArgb("#64748B") };

    private readonly Entry _shiftName = new() { Placeholder = "نام شیفت (مثلاً صبح)" };
    private readonly TimePicker _shiftStart = new() { Time = new TimeSpan(8, 0, 0), Format = "HH:mm" };
    private readonly TimePicker _shiftEnd = new() { Time = new TimeSpan(16, 0, 0), Format = "HH:mm" };
    private readonly Entry _hourlyWage = new() { Placeholder = "دستمزد هر ساعت", Text = "0", Keyboard = Keyboard.Numeric };
    private readonly VerticalStackLayout _shiftList = new() { Spacing = 7 };
    private readonly Picker _shiftPicker = new() { Title = "انتخاب شیفت برای شروع کار" };
    private readonly Entry _employeeName = new() { Placeholder = "نام صندوقدار / کارمند" };
    private readonly Picker _openAttendancePicker = new() { Title = "انتخاب شیفت فعال برای ثبت خروج" };
    private readonly Label _shiftStatus = new() { FontSize = 11, TextColor = Color.FromArgb("#64748B") };
    private readonly Label _payrollSummary = new() { FontSize = 12, TextColor = Color.FromArgb("#172B4D"), FontAttributes = FontAttributes.Bold };
    private readonly VerticalStackLayout _attendanceList = new() { Spacing = 7 };
    private readonly Button _saveShiftButton = SmallButton("افزودن شیفت", "#087F70");
    private int _editingShiftId;

    public SettingsPage(StoreDatabase db, MainPage sales)
    {
        _db = db;
        _sales = sales;
        _zarrIntegration = new ZarrIntegrationService(db);
        Title = "تنظیمات";
        FlowDirection = FlowDirection.RightToLeft;
        BackgroundColor = Color.FromArgb("#F3F6FB");

        _currency.Items.Add("تومان");
        _currency.Items.Add("ریال");
        _theme.Items.Add("روشن");
        _theme.Items.Add("تیره");
        _theme.Items.Add("سیستم");

        _saveShiftButton.Clicked += async (_, _) => await SaveShiftAsync();

        var storeCard = BuildStoreCard();
        var categoryCard = BuildCategoryCard();
        var toolsCard = BuildToolsCard();
        var zarrIntegrationCard = BuildZarrIntegrationCard();
        var shiftCard = BuildShiftCard();

        var rightColumn = new VerticalStackLayout
        {
            Spacing = 12,
            Children = { storeCard, categoryCard, zarrIntegrationCard, toolsCard }
        };

        var columns = new Grid
        {
            ColumnSpacing = 14,
            RowSpacing = 12,
            FlowDirection = FlowDirection.LeftToRight,
            HorizontalOptions = LayoutOptions.Fill
        };
        bool? lastWideLayout = null;

        void ArrangeColumns()
        {
            if (columns.Width <= 0) return;
            var wideLayout = columns.Width >= 980;
            if (lastWideLayout == wideLayout) return;
            lastWideLayout = wideLayout;
            columns.Children.Clear();
            columns.RowDefinitions.Clear();
            columns.ColumnDefinitions.Clear();

            if (wideLayout)
            {
                columns.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1.12, GridUnitType.Star)));
                columns.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
                columns.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                columns.Children.Add(shiftCard);
                Grid.SetColumn(shiftCard, 0);
                columns.Children.Add(rightColumn);
                Grid.SetColumn(rightColumn, 1);
            }
            else
            {
                columns.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
                columns.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                columns.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                columns.Children.Add(rightColumn);
                Grid.SetRow(rightColumn, 0);
                columns.Children.Add(shiftCard);
                Grid.SetRow(shiftCard, 1);
            }
        }

        columns.SizeChanged += (_, _) => ArrangeColumns();

        var heading = new HorizontalStackLayout
        {
            FlowDirection = FlowDirection.RightToLeft,
            Spacing = 10,
            Children =
            {
                new Label { Text = "⚙", FontSize = 25, TextColor = Color.FromArgb("#2457C5"), VerticalTextAlignment = TextAlignment.Center },
                new VerticalStackLayout
                {
                    Spacing = 0,
                    Children =
                    {
                        new Label { Text = "تنظیمات", FontSize = 25, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#172B4D") },
                        new Label { Text = "مدیریت فروشگاه، شیفت‌ها و دسته‌بندی محصولات", FontSize = 11, TextColor = Color.FromArgb("#64748B") }
                    }
                }
            }
        };

        var pageContent = new VerticalStackLayout
        {
            Padding = new Thickness(18, 14),
            Spacing = 14,
            Children = { heading, columns }
        };
        Content = new ScrollView
        {
            Orientation = ScrollOrientation.Vertical,
            Content = pageContent
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadSettingsAsync();
        await LoadZarrIntegrationSettingsAsync();
        await ReloadCategoriesAsync();
        await ReloadShiftsAsync();
        await ReloadOpenShiftsAsync();
        await ReloadAttendanceAsync();
    }

    private View BuildStoreCard()
    {
        var save = SmallButton("ذخیره تنظیمات", "#087F70");
        save.Clicked += async (_, _) => await SaveSettingsAsync();

        var catalog = SmallButton("ساخت و اشتراک کاتالوگ فروشگاه", "#2457C5");
        catalog.Clicked += async (_, _) =>
        {
            try
            {
                var products = await _db.GetProductsAsync();
                if (products.Count == 0)
                {
                    await DisplayAlert("کاتالوگ", "ابتدا چند محصول ثبت کنید.", "باشه");
                    return;
                }

                var approved = await DisplayAlert(
                    "خروجی کاتالوگ",
                    "نام، قیمت، تصویر و وضعیت موجودی کالاها در یک فایل HTML قابل اشتراک قرار می‌گیرند. ادامه می‌دهید؟",
                    "ساخت کاتالوگ",
                    "انصراف");
                if (!approved) return;

                var htmlFile = await StoreCatalogExporter.CreateAsync(_storeName.Text ?? string.Empty, products);
                await Share.Default.RequestAsync(new ShareFileRequest
                {
                    Title = "اشتراک کاتالوگ فروشگاه",
                    File = new ShareFile(htmlFile)
                });
            }
            catch (Exception ex)
            {
                await DisplayAlert("خطای کاتالوگ", ex.Message, "باشه");
            }
        };

        var identityGrid = new Grid
        {
            ColumnSpacing = 9,
            RowSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            },
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto)
            },
            FlowDirection = FlowDirection.RightToLeft,
            Children = { _storeName, _cashierName, _cashierShift, _taxRate }
        };
        Grid.SetRow(_cashierName, 0);
        Grid.SetColumn(_cashierName, 1);
        Grid.SetRow(_cashierShift, 1);
        Grid.SetColumn(_cashierShift, 0);
        Grid.SetRow(_taxRate, 1);
        Grid.SetColumn(_taxRate, 1);

        var appearanceGrid = new Grid
        {
            ColumnSpacing = 9,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            FlowDirection = FlowDirection.RightToLeft,
            Children = { _currency, _theme }
        };
        Grid.SetColumn(_theme, 1);

        return Card(new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                SectionTitle("اطلاعات فروشگاه", "▤"),
                identityGrid,
                appearanceGrid,
                save,
                _settingsStatus,
                new BoxView { HeightRequest = 1, Color = Color.FromArgb("#E8EDF4") },
                SectionTitle("کاتالوگ فروشگاه", "▦"),
                catalog
            }
        });
    }

    private View BuildCategoryCard()
    {
        var add = SmallButton("افزودن دسته‌بندی", "#087F70");
        add.Clicked += async (_, _) => await AddCategoryAsync();

        var addRow = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            FlowDirection = FlowDirection.LeftToRight,
            Children = { _newCategoryName, add }
        };
        Grid.SetColumn(add, 1);

        return Card(new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                SectionTitle("مدیریت دسته‌بندی محصولات", "▦"),
                addRow,
                _categoryList,
                _categoryStatus
            }
        });
    }

    private View BuildShiftCard()
    {
        var startLabel = FieldLabel("ساعت شروع");
        var endLabel = FieldLabel("ساعت پایان");
        var editorGrid = new Grid
        {
            ColumnSpacing = 8,
            RowSpacing = 5,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            },
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto)
            },
            FlowDirection = FlowDirection.RightToLeft,
            Children = { _shiftName, _hourlyWage, startLabel, endLabel, _shiftStart, _shiftEnd }
        };
        Grid.SetColumn(_hourlyWage, 1);
        Grid.SetRow(startLabel, 1);
        Grid.SetRow(endLabel, 1);
        Grid.SetColumn(endLabel, 1);
        Grid.SetRow(_shiftStart, 2);
        Grid.SetRow(_shiftEnd, 2);
        Grid.SetColumn(_shiftEnd, 1);

        var cancelEdit = SmallButton("لغو ویرایش", "#64748B");
        cancelEdit.Clicked += (_, _) => ClearShiftEditor();

        var editorActions = new HorizontalStackLayout
        {
            FlowDirection = FlowDirection.RightToLeft,
            Spacing = 7,
            Children = { _saveShiftButton, cancelEdit }
        };

        var shiftsHeading = SectionTitle("تعریف شیفت‌ها", "◷");
        var attendanceHeading = SectionTitle("ثبت کارکرد واقعی", "◴");

        var startShift = SmallButton("شروع شیفت", "#087F70");
        startShift.Clicked += async (_, _) => await StartSelectedShiftAsync();
        var endShift = SmallButton("ثبت پایان شیفت", "#D97706");
        endShift.Clicked += async (_, _) => await EndSelectedShiftAsync();

        var attendanceActions = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            FlowDirection = FlowDirection.RightToLeft,
            Children = { startShift, endShift }
        };
        Grid.SetColumn(endShift, 1);

        var attendanceInputs = new VerticalStackLayout
        {
            Spacing = 7,
            Children =
            {
                _shiftPicker,
                _employeeName,
                attendanceActions,
                _openAttendancePicker,
                _shiftStatus
            }
        };

        return Card(new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                shiftsHeading,
                _shiftList,
                new BoxView { HeightRequest = 1, Color = Color.FromArgb("#E8EDF4") },
                new Label { Text = "افزودن یا ویرایش شیفت", FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#334155") },
                editorGrid,
                editorActions,
                new BoxView { HeightRequest = 1, Color = Color.FromArgb("#E8EDF4") },
                attendanceHeading,
                attendanceInputs,
                _payrollSummary,
                _attendanceList
            }
        });
    }

    private View BuildToolsCard()
    {
        var account = SmallButton("حساب کاربری / ثبت حساب", "#2457C5");
        account.Clicked += async (_, _) =>
        {
            var action = await DisplayActionSheet("حساب کاربری", "انصراف", null, "ساخت حساب محلی", "نمایش وضعیت حساب");
            if (action == "ساخت حساب محلی")
                await Navigation.PushAsync(new RegisterPage(_db, _sales));
            else if (action == "نمایش وضعیت حساب")
            {
                var exists = await _db.HasAccountAsync();
                await DisplayAlert("وضعیت حساب",
                    exists ? "حساب محلی روی این دستگاه وجود دارد." : "حساب محلی ثبت نشده است.",
                    "باشه");
            }
        };

        var backup = SmallButton("پشتیبان‌گیری و بازیابی", "#475569");
        backup.Clicked += async (_, _) => await Navigation.PushAsync(new BackupPage(_db));

        return Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                SectionTitle("تنظیمات کاربری", "⚙"),
                new HorizontalStackLayout { Spacing = 8, Children = { account, backup } }
            }
        });
    }

    private View BuildZarrIntegrationCard()
    {
        var save = SmallButton("ذخیره اتصال", "#087F70");
        save.Clicked += async (_, _) =>
        {
            try
            {
                await _zarrIntegration.SaveConnectionAsync(
                    _zarrApiUrl.Text ?? string.Empty,
                    _zarrToken.Text);
                _zarrToken.Text = string.Empty;
                _zarrIntegrationStatus.Text = "نشانی سرور و کلید اتصال در فضای امن ذخیره شدند.";
                await LoadZarrIntegrationSettingsAsync();
            }
            catch (Exception ex)
            {
                _zarrIntegrationStatus.Text = "ذخیره اتصال انجام نشد: " + ex.Message;
            }
        };

        var sync = SmallButton("همگام‌سازی کالا، موجودی و فروش‌ها", "#2457C5");
        sync.Clicked += async (_, _) =>
        {
            try
            {
                sync.IsEnabled = false;
                var result = await _zarrIntegration.SyncAsync();
                _zarrIntegrationStatus.Text = "همگام‌سازی موفق؛ " +
                    result.ProductCount.ToString(CultureInfo.InvariantCulture) +
                    " کالا دریافت شد و " +
                    result.SyncedSalesCount.ToString(CultureInfo.InvariantCulture) +
                    " فروش در زر ثبت شد.";
                _zarrSnapshotSummary.Text =
                    "انبار: " + result.WarehouseName +
                    " | کالاهای دارای موجودی: " +
                    result.InStockProductCount.ToString(CultureInfo.InvariantCulture) +
                    " | تطبیق خودکار کالا: " +
                    result.AutoMappedProductCount.ToString(CultureInfo.InvariantCulture) +
                    " | فروش نیازمند بررسی: " +
                    result.NeedsAttentionSalesCount.ToString(CultureInfo.InvariantCulture) +
                    " | ارز پایه: " + result.BaseCurrencyName +
                    " | زمان: " + result.SyncedAtUtc.ToLocalTime().ToString("yyyy/MM/dd HH:mm");
                await LoadZarrProductMappingsAsync();
            }
            catch (Exception ex)
            {
                _zarrIntegrationStatus.Text = "همگام‌سازی انجام نشد: " + ex.Message;
            }
            finally
            {
                sync.IsEnabled = true;
            }
        };

        var disconnect = SmallButton("قطع اتصال", "#B42318");
        disconnect.Clicked += async (_, _) =>
        {
            var confirmed = await DisplayAlert(
                "قطع اتصال زر",
                "کلید دسترسی حذف و snapshot محلی کاتالوگ و موجودی پاک می‌شود. ادامه می‌دهید؟",
                "قطع اتصال",
                "انصراف");
            if (!confirmed) return;

            try
            {
                await _zarrIntegration.DisconnectAsync();
                _zarrApiUrl.Text = string.Empty;
                _zarrToken.Text = string.Empty;
                _zarrIntegrationStatus.Text = "اتصال زر قطع شد.";
                _zarrSnapshotSummary.Text = string.Empty;
                _zarrProductMappingList.Children.Clear();
            }
            catch (Exception ex)
            {
                _zarrIntegrationStatus.Text = "قطع اتصال کامل نشد: " + ex.Message;
            }
        };

        return Card(new VerticalStackLayout
        {
            Spacing = 9,
            Children =
            {
                SectionTitle("اتصال به زر | انبار مادر", "⇄"),
                new Label
                {
                    Text = "کاتالوگ و موجودی انبار منتخب را دریافت کنید و در صورت داشتن مجوز sales.write، فروش‌های مجاز صندوق را به زر ارسال کنید.",
                    FontSize = 11,
                    TextColor = Color.FromArgb("#64748B")
                },
                _zarrApiUrl,
                _zarrToken,
                new HorizontalStackLayout
                {
                    Spacing = 7,
                    Children = { save, sync, disconnect }
                },
                _zarrIntegrationStatus,
                _zarrSnapshotSummary,
                new Label
                {
                    Text = "تطبیق دستی کالاهای بدون SKU یا بارکد مشترک",
                    FontSize = 11,
                    FontAttributes = FontAttributes.Bold
                },
                _zarrProductMappingList,
                new Label
                {
                    Text = "فروش‌های نقدی و کارت‌خوان با مجوز sales.write، پس از تطبیق کالا و یکسان بودن ارز فروشگاه با ارز پایه زر ارسال می‌شوند. فروش نسیه تا زمان نگاشت مشتری ارسال نمی‌شود. برای اتصال بین دستگاه‌ها، API زر باید روی HTTPS در دسترس باشد.",
                    FontSize = 10,
                    TextColor = Color.FromArgb("#9A6B00")
                }
            }
        });
    }

    private async Task LoadZarrProductMappingsAsync()
    {
        try
        {
            _zarrProductMappingList.Children.Clear();
            var snapshots = await _db.GetZarrSnapshotAsync();
            if (snapshots.Count == 0)
            {
                _zarrProductMappingList.Children.Add(new Label
                {
                    Text = "پس از اولین همگام‌سازی، کالاهای نیازمند تطبیق در این قسمت نمایش داده می‌شوند.",
                    FontSize = 10,
                    TextColor = Color.FromArgb("#64748B")
                });
                return;
            }

            var mappings = await _db.GetZarrProductMappingsAsync();
            var mappedExternalIds = mappings
                .Select(x => x.ExternalProductId)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var usedLocalIds = mappings.Select(x => x.LocalProductId).ToHashSet();
            var localProducts = (await _db.GetProductsAsync())
                .Where(x => !usedLocalIds.Contains(x.Id))
                .ToList();
            var unmapped = snapshots
                .Where(x => !mappedExternalIds.Contains(x.ExternalProductId))
                .Take(12)
                .ToList();

            if (unmapped.Count == 0)
            {
                _zarrProductMappingList.Children.Add(new Label
                {
                    Text = "همه کالاهای snapshot یا به‌صورت خودکار یا دستی تطبیق داده شده‌اند.",
                    FontSize = 10,
                    TextColor = Color.FromArgb("#087F70")
                });
                return;
            }

            if (localProducts.Count == 0)
            {
                _zarrProductMappingList.Children.Add(new Label
                {
                    Text = "کالای محلی آزاد برای تطبیق وجود ندارد. ابتدا کالاهای صندوق را بررسی کنید.",
                    FontSize = 10,
                    TextColor = Color.FromArgb("#9A6B00")
                });
                return;
            }

            foreach (var remote in unmapped)
            {
                var picker = new Picker
                {
                    Title = "انتخاب کالای محلی صندوق",
                    ItemsSource = localProducts,
                    ItemDisplayBinding = new Binding(nameof(Product.Name))
                };
                var save = SmallButton("ثبت تطبیق", "#2457C5");
                save.Clicked += async (_, _) =>
                {
                    if (picker.SelectedItem is not Product selected)
                    {
                        _zarrIntegrationStatus.Text = "ابتدا کالای محلی متناظر را انتخاب کنید.";
                        return;
                    }

                    try
                    {
                        await _db.SaveZarrProductMappingAsync(remote.ExternalProductId, selected.Id);
                        _zarrIntegrationStatus.Text = "تطبیق «" + remote.Name + "» ذخیره شد.";
                        await _zarrIntegration.TrySyncPendingSalesOnlyAsync();
                        await LoadZarrIntegrationSettingsAsync();
                    }
                    catch (Exception ex)
                    {
                        _zarrIntegrationStatus.Text = "ذخیره تطبیق انجام نشد: " + ex.Message;
                    }
                };

                _zarrProductMappingList.Children.Add(new VerticalStackLayout
                {
                    Spacing = 5,
                    Padding = new Thickness(0, 5),
                    Children =
                    {
                        new Label
                        {
                            Text = remote.Name + " | SKU: " + remote.Sku + " | بارکد: " + remote.Barcode,
                            FontSize = 11,
                            TextColor = Color.FromArgb("#334155")
                        },
                        picker,
                        save
                    }
                });
            }

            if (snapshots.Count(x => !mappedExternalIds.Contains(x.ExternalProductId)) > unmapped.Count)
            {
                _zarrProductMappingList.Children.Add(new Label
                {
                    Text = "برای جلوگیری از شلوغی، فقط ۱۲ کالای اول نمایش داده شده‌اند.",
                    FontSize = 10,
                    TextColor = Color.FromArgb("#64748B")
                });
            }
        }
        catch (Exception ex)
        {
            _zarrProductMappingList.Children.Clear();
            _zarrProductMappingList.Children.Add(new Label
            {
                Text = "بارگذاری تطبیق کالاها انجام نشد: " + ex.Message,
                FontSize = 10,
                TextColor = Color.FromArgb("#B42318")
            });
        }
    }

    private async Task LoadZarrIntegrationSettingsAsync()
    {
        try
        {
            _zarrApiUrl.Text = await _zarrIntegration.GetApiBaseUrlAsync() ?? string.Empty;
            var hasToken = await _zarrIntegration.HasSavedTokenAsync();
            _zarrToken.Placeholder = hasToken
                ? "کلید محرمانه در SecureStorage ذخیره شده است"
                : "zarr_int_...";
            var lastSync = await _zarrIntegration.GetLastSyncAsync();
            var warehouse = await _zarrIntegration.GetWarehouseNameAsync();
            var currency = await _zarrIntegration.GetBaseCurrencyNameAsync();
            var salesWriteEnabled = await _zarrIntegration.GetSalesWriteEnabledAsync();
            var salesWriteLabel = salesWriteEnabled
                ? "ثبت فروش در زر: مجاز"
                : "ثبت فروش در زر: غیرفعال (مجوز sales.write لازم است)";
            var snapshot = await _db.GetZarrSnapshotAsync();
            var queuedSales = await _db.GetPendingZarrSalesAsync();
            var attentionSales = queuedSales.Count(x => x.Status == "NeedsAttention");
            var latestSalesError = queuedSales
                .FirstOrDefault(x => x.Status == "NeedsAttention" && !string.IsNullOrWhiteSpace(x.LastError))
                ?.LastError;

            _zarrSnapshotSummary.Text = snapshot.Count == 0
                ? "هنوز snapshot از زر دریافت نشده است. | " + salesWriteLabel
                : "انبار: " + (warehouse ?? "نامشخص") +
                  " | کالاهای همگام‌شده: " +
                  snapshot.Count.ToString(CultureInfo.InvariantCulture) +
                  " | ارز پایه: " + (currency ?? "نامشخص") +
                  " | " + salesWriteLabel +
                  " | فروش‌های ارسال‌نشده: " +
                  queuedSales.Count.ToString(CultureInfo.InvariantCulture) +
                  " | نیازمند بررسی: " +
                  attentionSales.ToString(CultureInfo.InvariantCulture) +
                  (string.IsNullOrWhiteSpace(latestSalesError) ? string.Empty : " | خطا: " + latestSalesError) +
                  " | آخرین همگام‌سازی: " + (lastSync ?? "نامشخص");
            await LoadZarrProductMappingsAsync();
            if (string.IsNullOrWhiteSpace(_zarrIntegrationStatus.Text))
            {
                _zarrIntegrationStatus.Text = hasToken
                    ? "کلید اتصال به‌صورت امن ذخیره شده است."
                    : "هنوز اتصال زر پیکربندی نشده است.";
            }
        }
        catch (Exception ex)
        {
            _zarrIntegrationStatus.Text = "خواندن وضعیت اتصال انجام نشد: " + ex.Message;
        }
    }

    private async Task LoadSettingsAsync()
    {
        try
        {
            _storeName.Text = await _db.GetSettingAsync("ui.storeName") ?? string.Empty;
            _cashierName.Text = await _db.GetSettingAsync("ui.cashierName") ?? string.Empty;
            _cashierShift.Text = await _db.GetSettingAsync("ui.cashierShift") ?? string.Empty;
            _employeeName.Text = _cashierName.Text;
            _taxRate.Text = await _db.GetSettingAsync("sales.taxRatePercent") ?? "0";
            _currency.SelectedIndex = (await _db.GetSettingAsync("ui.currency")) == "ریال" ? 1 : 0;
            Money.SetUnit(_currency.SelectedItem?.ToString());

            var theme = await _db.GetSettingAsync("ui.theme");
            _theme.SelectedIndex = theme == "تیره" ? 1 : theme == "سیستم" ? 2 : 0;
        }
        catch (Exception ex)
        {
            _settingsStatus.Text = "بارگذاری تنظیمات ناموفق بود: " + ex.Message;
        }
    }

    private async Task SaveSettingsAsync()
    {
        try
        {
            if (!TryParseDecimal(_taxRate.Text, out var taxPercent) || taxPercent < 0 || taxPercent > 100)
                throw new InvalidOperationException("نرخ مالیات باید عددی بین صفر تا صد باشد.");

            await _db.SetSettingAsync("ui.storeName", _storeName.Text?.Trim() ?? string.Empty);
            await _db.SetSettingAsync("ui.cashierName", _cashierName.Text?.Trim() ?? string.Empty);
            await _db.SetSettingAsync("ui.cashierShift", _cashierShift.Text?.Trim() ?? string.Empty);
            await _db.SetSettingAsync("sales.taxRatePercent", taxPercent.ToString(CultureInfo.InvariantCulture));
            await _db.SetSettingAsync("ui.currency", _currency.SelectedItem?.ToString() ?? "تومان");
            await _db.SetSettingAsync("ui.theme", _theme.SelectedItem?.ToString() ?? "روشن");

            Application.Current!.UserAppTheme = _theme.SelectedIndex == 1 ? AppTheme.Dark :
                _theme.SelectedIndex == 2 ? AppTheme.Unspecified : AppTheme.Light;
            Money.SetUnit(_currency.SelectedItem?.ToString());
            _employeeName.Text = _cashierName.Text;
            _settingsStatus.Text = "تنظیمات ذخیره شد.";
        }
        catch (Exception ex)
        {
            await DisplayAlert("ذخیره تنظیمات", ex.Message, "باشه");
        }
    }

    private async Task AddCategoryAsync()
    {
        try
        {
            await _db.AddCategoryAsync(_newCategoryName.Text ?? string.Empty);
            _newCategoryName.Text = string.Empty;
            _categoryStatus.Text = "دسته‌بندی جدید اضافه شد.";
            await ReloadCategoriesAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("دسته‌بندی", ex.Message, "باشه");
        }
    }

    private async Task ReloadCategoriesAsync()
    {
        try
        {
            var categories = await _db.GetCategoriesAsync();
            var products = await _db.GetProductsAsync();
            _categoryList.Children.Clear();

            if (categories.Count == 0)
            {
                _categoryList.Children.Add(new Label
                {
                    Text = "هنوز دسته‌بندی ثبت نشده است.",
                    FontSize = 11,
                    TextColor = Color.FromArgb("#64748B")
                });
                return;
            }

            foreach (var category in categories)
            {
                var count = products.Count(x => x.Category == category.Name);
                var details = new VerticalStackLayout
                {
                    Spacing = 2,
                    VerticalOptions = LayoutOptions.Center,
                    Children =
                    {
                        new Label { Text = category.Name, FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#172B4D") },
                        new Label { Text = $"{ToPersianDigits(count.ToString(CultureInfo.InvariantCulture))} کالا", FontSize = 10, TextColor = Color.FromArgb("#64748B") }
                    }
                };

                var edit = SmallButton("ویرایش", "#2457C5", 66);
                edit.Clicked += async (_, _) => await EditCategoryAsync(category);
                var delete = SmallButton("حذف", "#DC5757", 58);
                delete.Clicked += async (_, _) => await DeleteCategoryAsync(category);

                var row = new Grid
                {
                    Padding = new Thickness(8, 5),
                    ColumnSpacing = 7,
                    ColumnDefinitions =
                    {
                        new ColumnDefinition(GridLength.Star),
                        new ColumnDefinition(GridLength.Auto),
                        new ColumnDefinition(GridLength.Auto)
                    },
                    FlowDirection = FlowDirection.LeftToRight,
                    Children = { details, edit, delete }
                };
                Grid.SetColumn(edit, 1);
                Grid.SetColumn(delete, 2);

                _categoryList.Children.Add(new Border
                {
                    Padding = new Thickness(7, 5),
                    Background = new SolidColorBrush(Color.FromArgb("#F8FAFC")),
                    Stroke = new SolidColorBrush(Color.FromArgb("#E7EDF5")),
                    StrokeThickness = 1,
                    StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(10) },
                    Content = row
                });
            }
        }
        catch (Exception ex)
        {
            _categoryStatus.Text = "بارگذاری دسته‌بندی‌ها ناموفق بود: " + ex.Message;
        }
    }

    private async Task EditCategoryAsync(ProductCategory category)
    {
        var newName = await DisplayPromptAsync(
            "ویرایش دسته‌بندی",
            "نام جدید دسته‌بندی را وارد کنید:",
            "ذخیره",
            "انصراف",
            initialValue: category.Name,
            maxLength: 80);
        if (newName is null) return;

        try
        {
            await _db.RenameCategoryAsync(category.Id, newName);
            _categoryStatus.Text = "نام دسته‌بندی و محصولات وابسته به‌روزرسانی شد.";
            await ReloadCategoriesAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("ویرایش دسته‌بندی", ex.Message, "باشه");
        }
    }

    private async Task DeleteCategoryAsync(ProductCategory category)
    {
        var productCount = (await _db.GetProductsAsync()).Count(x => x.Category == category.Name);
        var message = productCount == 0
            ? $"دسته‌بندی «{category.Name}» حذف شود؟"
            : $"{productCount} کالا در این دسته قرار دارند. با حذف دسته، کالاها بدون دسته‌بندی باقی می‌مانند. ادامه می‌دهید؟";
        if (!await DisplayAlert("حذف دسته‌بندی", message, "حذف", "انصراف")) return;

        try
        {
            await _db.DeleteCategoryAsync(category.Id);
            _categoryStatus.Text = "دسته‌بندی حذف شد؛ اطلاعات کالاها حفظ شدند.";
            await ReloadCategoriesAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("حذف دسته‌بندی", ex.Message, "باشه");
        }
    }

    private async Task SaveShiftAsync()
    {
        try
        {
            if (!TryParseDecimal(_hourlyWage.Text, out var wage) || wage < 0)
                throw new InvalidOperationException("دستمزد ساعتی باید یک عدد صفر یا بزرگ‌تر باشد.");

            await _db.SaveShiftDefinitionAsync(new ShiftDefinition
            {
                Id = _editingShiftId,
                Name = _shiftName.Text ?? string.Empty,
                StartTime = FormatTime(_shiftStart.Time ?? TimeSpan.Zero),
                EndTime = FormatTime(_shiftEnd.Time ?? TimeSpan.Zero),
                HourlyWage = wage
            });

            ClearShiftEditor();
            await ReloadShiftsAsync();
            _shiftStatus.Text = "تعریف شیفت ذخیره شد.";
        }
        catch (Exception ex)
        {
            await DisplayAlert("تعریف شیفت", ex.Message, "باشه");
        }
    }

    private async Task ReloadShiftsAsync()
    {
        try
        {
            var selectedId = (_shiftPicker.SelectedItem as ShiftDefinition)?.Id;
            var shifts = await _db.GetShiftDefinitionsAsync();

            _shiftPicker.ItemsSource = null;
            _shiftPicker.ItemDisplayBinding = new Binding(nameof(ShiftDefinition.Name));
            _shiftPicker.ItemsSource = shifts;
            _shiftPicker.SelectedItem = shifts.FirstOrDefault(x => x.Id == selectedId) ?? shifts.FirstOrDefault();

            _shiftList.Children.Clear();
            if (shifts.Count == 0)
            {
                _shiftList.Children.Add(new Label
                {
                    Text = "هنوز شیفتی تعریف نشده است.",
                    FontSize = 11,
                    TextColor = Color.FromArgb("#64748B")
                });
                return;
            }

            foreach (var shift in shifts)
            {
                var info = new VerticalStackLayout
                {
                    Spacing = 2,
                    VerticalOptions = LayoutOptions.Center,
                    Children =
                    {
                        new Label { Text = shift.Name, FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#172B4D") },
                        new Label { Text = $"{shift.StartTime} تا {shift.EndTime}  •  ساعتی {Money.Format(shift.HourlyWage)}", FontSize = 10, TextColor = Color.FromArgb("#64748B") }
                    }
                };

                var edit = SmallButton("ویرایش", "#2457C5", 66);
                edit.Clicked += (_, _) => LoadShiftForEdit(shift);
                var delete = SmallButton("حذف", "#DC5757", 58);
                delete.Clicked += async (_, _) => await DeleteShiftAsync(shift);

                var row = new Grid
                {
                    Padding = new Thickness(8, 5),
                    ColumnSpacing = 7,
                    ColumnDefinitions =
                    {
                        new ColumnDefinition(GridLength.Star),
                        new ColumnDefinition(GridLength.Auto),
                        new ColumnDefinition(GridLength.Auto)
                    },
                    FlowDirection = FlowDirection.LeftToRight,
                    Children = { info, edit, delete }
                };
                Grid.SetColumn(edit, 1);
                Grid.SetColumn(delete, 2);

                _shiftList.Children.Add(new Border
                {
                    Padding = new Thickness(7, 5),
                    Background = new SolidColorBrush(Color.FromArgb("#F8FAFC")),
                    Stroke = new SolidColorBrush(Color.FromArgb("#E7EDF5")),
                    StrokeThickness = 1,
                    StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(10) },
                    Content = row
                });
            }
        }
        catch (Exception ex)
        {
            _shiftStatus.Text = "بارگذاری شیفت‌ها ناموفق بود: " + ex.Message;
        }
    }

    private void LoadShiftForEdit(ShiftDefinition shift)
    {
        _editingShiftId = shift.Id;
        _shiftName.Text = shift.Name;
        _shiftStart.Time = ParseTime(shift.StartTime);
        _shiftEnd.Time = ParseTime(shift.EndTime);
        _hourlyWage.Text = Money.Number(shift.HourlyWage);
        _saveShiftButton.Text = "ذخیره تغییرات";
        _shiftStatus.Text = $"در حال ویرایش «{shift.Name}»";
    }

    private void ClearShiftEditor()
    {
        _editingShiftId = 0;
        _shiftName.Text = string.Empty;
        _shiftStart.Time = new TimeSpan(8, 0, 0);
        _shiftEnd.Time = new TimeSpan(16, 0, 0);
        _hourlyWage.Text = "0";
        _saveShiftButton.Text = "افزودن شیفت";
    }

    private async Task DeleteShiftAsync(ShiftDefinition shift)
    {
        if (!await DisplayAlert("حذف شیفت", $"شیفت «{shift.Name}» حذف شود؟ سوابق کارکرد قبلی حفظ می‌شوند.", "حذف", "انصراف"))
            return;

        try
        {
            await _db.DeleteShiftDefinitionAsync(shift.Id);
            if (_editingShiftId == shift.Id) ClearShiftEditor();
            await ReloadShiftsAsync();
            _shiftStatus.Text = "شیفت حذف شد؛ سوابق قبلی باقی ماندند.";
        }
        catch (Exception ex)
        {
            await DisplayAlert("حذف شیفت", ex.Message, "باشه");
        }
    }

    private async Task StartSelectedShiftAsync()
    {
        try
        {
            if (_shiftPicker.SelectedItem is not ShiftDefinition shift)
                throw new InvalidOperationException("ابتدا یک شیفت تعریف و انتخاب کنید.");

            var employee = _employeeName.Text?.Trim() ?? string.Empty;
            await _db.StartShiftAsync(shift.Id, employee);
            _shiftStatus.Text = $"شیفت «{shift.Name}» برای {employee} آغاز شد.";
            await ReloadOpenShiftsAsync();
            await ReloadAttendanceAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("شروع شیفت", ex.Message, "باشه");
        }
    }

    private async Task EndSelectedShiftAsync()
    {
        try
        {
            if (_openAttendancePicker.SelectedItem is not ShiftAttendance attendance)
                throw new InvalidOperationException("برای ثبت خروج، یک شیفت فعال انتخاب کنید.");

            var ended = await _db.EndShiftAsync(attendance.Id);
            _shiftStatus.Text =
                $"پایان شیفت ثبت شد؛ کارکرد: {FormatDuration(ended.WorkedMinutes)} • دستمزد: {Money.Format(ended.WageAmount)}";
            await ReloadOpenShiftsAsync();
            await ReloadAttendanceAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("پایان شیفت", ex.Message, "باشه");
        }
    }

    private async Task ReloadOpenShiftsAsync()
    {
        var open = await _db.GetOpenShiftAttendancesAsync();
        var selectedId = (_openAttendancePicker.SelectedItem as ShiftAttendance)?.Id;
        _openAttendancePicker.ItemsSource = null;
        _openAttendancePicker.ItemDisplayBinding = new Binding(nameof(ShiftAttendance.PickerLabel));
        _openAttendancePicker.ItemsSource = open;
        _openAttendancePicker.SelectedItem = open.FirstOrDefault(x => x.Id == selectedId) ?? open.FirstOrDefault();

        if (open.Count == 0)
        {
            _shiftStatus.Text = "در حال حاضر هیچ شیفت بازی ثبت نشده است.";
            return;
        }

        _shiftStatus.Text = $"{ToPersianDigits(open.Count.ToString(CultureInfo.InvariantCulture))} شیفت فعال؛ برای ثبت خروج، مورد مربوط را انتخاب کنید.";
    }

    private async Task ReloadAttendanceAsync()
    {
        var attendance = await _db.GetShiftAttendancesAsync(500);
        var now = DateTime.Now;
        var currentMonth = attendance.Where(x =>
            x.StartedAtLocal.Year == now.Year &&
            x.StartedAtLocal.Month == now.Month &&
            x.EndedAtLocal.HasValue).ToList();

        var monthMinutes = currentMonth.Sum(x => x.WorkedMinutes);
        var monthWage = currentMonth.Sum(x => x.WageAmount);
        _payrollSummary.Text =
            $"کارکرد ثبت‌شده این ماه: {FormatDuration(monthMinutes)}  •  مجموع دستمزد: {Money.Format(monthWage)}";

        _attendanceList.Children.Clear();
        var recent = attendance.Take(10).ToList();
        if (recent.Count == 0)
        {
            _attendanceList.Children.Add(new Label
            {
                Text = "هنوز سابقه‌ای برای کارکرد ثبت نشده است.",
                FontSize = 11,
                TextColor = Color.FromArgb("#64748B")
            });
            return;
        }

        foreach (var item in recent)
        {
            var endText = item.EndedAtLocal.HasValue
                ? item.EndedAtLocal.Value.ToString("HH:mm", CultureInfo.InvariantCulture)
                : "در حال کار";
            var worked = item.EndedAtLocal.HasValue ? FormatDuration(item.WorkedMinutes) : "شیفت باز";
            var pay = item.EndedAtLocal.HasValue ? Money.Format(item.WageAmount) : "پس از ثبت خروج محاسبه می‌شود";

            var detail = new VerticalStackLayout
            {
                Spacing = 2,
                Children =
                {
                    new Label { Text = $"{item.EmployeeName}  •  {item.ShiftName}", FontSize = 11, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#172B4D") },
                    new Label { Text = $"{item.StartedAtLocal:yyyy/MM/dd}  |  {item.StartedAtLocal:HH:mm} تا {endText}", FontSize = 10, TextColor = Color.FromArgb("#64748B") },
                    new Label { Text = $"کارکرد: {worked}  •  دستمزد: {pay}", FontSize = 10, TextColor = Color.FromArgb("#087F70") }
                }
            };

            _attendanceList.Children.Add(new Border
            {
                Padding = new Thickness(9, 7),
                Background = new SolidColorBrush(Color.FromArgb("#F8FAFC")),
                Stroke = new SolidColorBrush(Color.FromArgb("#E7EDF5")),
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(10) },
                Content = detail
            });
        }
    }

    private async Task ReloadAllAsync()
    {
        await ReloadCategoriesAsync();
        await ReloadShiftsAsync();
        await ReloadOpenShiftsAsync();
        await ReloadAttendanceAsync();
    }

    private static View SectionTitle(string title, string glyph)
    {
        return new HorizontalStackLayout
        {
            FlowDirection = FlowDirection.RightToLeft,
            Spacing = 8,
            Children =
            {
                new Label { Text = glyph, FontSize = 17, TextColor = Color.FromArgb("#2457C5"), VerticalTextAlignment = TextAlignment.Center },
                new Label { Text = title, FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#172B4D"), VerticalTextAlignment = TextAlignment.Center }
            }
        };
    }

    private static Label FieldLabel(string title) => new()
    {
        Text = title,
        FontSize = 10,
        TextColor = Color.FromArgb("#64748B")
    };

    private static Border Card(View content)
    {
        return new Border
        {
            Padding = new Thickness(14),
            Background = new SolidColorBrush(Colors.White),
            Stroke = new SolidColorBrush(Color.FromArgb("#E1E7F0")),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(15) },
            Content = content
        };
    }

    private static Button SmallButton(string title, string color, double width = -1)
    {
        var button = new Button
        {
            Text = title,
            FontSize = 11,
            Padding = new Thickness(11, 6),
            HeightRequest = 35,
            CornerRadius = 9,
            BackgroundColor = Color.FromArgb(color),
            TextColor = Colors.White
        };
        if (width > 0) button.WidthRequest = width;
        return button;
    }

    private static string FormatTime(TimeSpan time) => time.ToString(@"hh\:mm", CultureInfo.InvariantCulture);

    private static TimeSpan ParseTime(string value) =>
        TimeSpan.TryParse(value, CultureInfo.InvariantCulture, out var time) ? time : new TimeSpan(8, 0, 0);

    private static bool TryParseDecimal(string? input, out decimal value)
    {
        var normalized = NormalizeDigits(input)
            .Replace("٬", string.Empty)
            .Replace(",", string.Empty)
            .Replace("٫", ".");
        return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }

    private static string NormalizeDigits(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        return value.Trim()
            .Replace('۰', '0').Replace('۱', '1').Replace('۲', '2').Replace('۳', '3')
            .Replace('۴', '4').Replace('۵', '5').Replace('۶', '6').Replace('۷', '7')
            .Replace('۸', '8').Replace('۹', '9')
            .Replace('٠', '0').Replace('١', '1').Replace('٢', '2').Replace('٣', '3')
            .Replace('٤', '4').Replace('٥', '5').Replace('٦', '6').Replace('٧', '7')
            .Replace('٨', '8').Replace('٩', '9');
    }

    private static string ToPersianDigits(string value) =>
        value.Replace('0', '۰').Replace('1', '۱').Replace('2', '۲').Replace('3', '۳')
             .Replace('4', '۴').Replace('5', '۵').Replace('6', '۶').Replace('7', '۷')
             .Replace('8', '۸').Replace('9', '۹');

    private static string FormatDuration(int minutes)
    {
        var hours = Math.Max(0, minutes) / 60;
        var remaining = Math.Max(0, minutes) % 60;
        return $"{ToPersianDigits(hours.ToString(CultureInfo.InvariantCulture))} ساعت و {ToPersianDigits(remaining.ToString(CultureInfo.InvariantCulture))} دقیقه";
    }
}
