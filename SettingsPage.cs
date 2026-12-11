using AdvancedShoppingApp.Services;
using AdvancedShoppingApp.Models;

namespace AdvancedShoppingApp;

public sealed class SettingsPage : ContentPage
{
    public SettingsPage(StoreDatabase db, MainPage sales)
    {
        Title = "تنظیمات";
        FlowDirection = FlowDirection.RightToLeft;
        BackgroundColor = Color.FromArgb("#F4F7FB");
        var storeName = new Entry { Placeholder = "نام فروشگاه", TextColor = Colors.Black };
        var cashierName = new Entry { Placeholder = "نام صندوقدار (اختیاری)", TextColor = Colors.Black };
        var cashierShift = new Entry { Placeholder = "شیفت و شماره صندوق (مثلاً شیفت صبح • صندوق ۱)", TextColor = Colors.Black };
        var taxRate = new Entry { Placeholder = "نرخ مالیات بر ارزش افزوده (درصد)", Text = "0", Keyboard = Keyboard.Numeric, TextColor = Colors.Black };
        var currency = new Picker { Title = "واحد پول", TextColor = Colors.Black, TitleColor = Colors.Gray };
        currency.Items.Add("تومان");
        currency.Items.Add("ریال");
        var theme = new Picker { Title = "ظاهر برنامه", TextColor = Colors.Black, TitleColor = Colors.Gray };
        theme.Items.Add("روشن");
        theme.Items.Add("تیره");
        theme.Items.Add("سیستم");
        var note = new Label { TextColor = Color.FromArgb("#425466") };
        var save = new Button { Text = "ذخیره تنظیمات", BackgroundColor = Color.FromArgb("#087F70"), TextColor = Colors.White };
        save.Clicked += async (_, _) =>
        {
            var normalizedTax = (taxRate.Text ?? "0").Trim()
                .Replace('۰', '0').Replace('۱', '1').Replace('۲', '2').Replace('۳', '3')
                .Replace('۴', '4').Replace('۵', '5').Replace('۶', '6').Replace('۷', '7')
                .Replace('۸', '8').Replace('۹', '9').Replace('٫', '.').Replace('٬', ',');
            if (!decimal.TryParse(normalizedTax, System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture, out var taxPercent) ||
                taxPercent < 0 || taxPercent > 100)
            {
                await DisplayAlert("نرخ مالیات", "نرخ مالیات باید عددی بین صفر تا صد باشد.", "باشه");
                return;
            }
            await db.SetSettingAsync("ui.storeName", storeName.Text?.Trim() ?? "");
            await db.SetSettingAsync("ui.cashierName", cashierName.Text?.Trim() ?? "");
            await db.SetSettingAsync("ui.cashierShift", cashierShift.Text?.Trim() ?? "");
            await db.SetSettingAsync("sales.taxRatePercent", taxPercent.ToString(System.Globalization.CultureInfo.InvariantCulture));
            await db.SetSettingAsync("ui.currency", currency.SelectedItem?.ToString() ?? "تومان");
            await db.SetSettingAsync("ui.theme", theme.SelectedItem?.ToString() ?? "روشن");
            // Default light theme keeps the existing fixed-color layouts readable.
            Application.Current!.UserAppTheme = theme.SelectedIndex == 1 ? AppTheme.Dark :
                theme.SelectedIndex == 2 ? AppTheme.Unspecified : AppTheme.Light;
            Money.SetUnit(currency.SelectedItem?.ToString());
            note.Text = "تنظیمات ذخیره شد. واحد پول در سراسر برنامه اعمال می‌شود.";
        };
        var account = new Button { Text = "حساب کاربری / ثبت حساب", BackgroundColor = Color.FromArgb("#2457C5"), TextColor = Colors.White };
        account.Clicked += async (_, _) =>
        {
            var action = await DisplayActionSheet("حساب کاربری", "انصراف", null, "ساخت حساب محلی", "نمایش وضعیت حساب");
            if (action == "ساخت حساب محلی")
                await Navigation.PushAsync(new RegisterPage(db, sales));
            else if (action == "نمایش وضعیت حساب")
            {
                var exists = await db.HasAccountAsync();
                await DisplayAlert("وضعیت حساب", exists ? "حساب محلی روی این دستگاه وجود دارد." : "حساب محلی ثبت نشده است.", "باشه");
            }
        };
        var backup = new Button { Text = "پشتیبان‌گیری و بازیابی", BackgroundColor = Color.FromArgb("#334155"), TextColor = Colors.White };
        backup.Clicked += async (_, _) => await Navigation.PushAsync(new BackupPage(db));
        var exportCatalog = new Button { Text = "ساخت و اشتراک کاتالوگ تک‌صفحه‌ای فروشگاه", BackgroundColor = Color.FromArgb("#2457C5"), TextColor = Colors.White };
        exportCatalog.Clicked += async (_, _) =>
        {
            try
            {
                var products = await db.GetProductsAsync();
                if (products.Count == 0)
                {
                    await DisplayAlert("کاتالوگ", "ابتدا چند محصول ثبت کنید.", "باشه");
                    return;
                }
                var approved = await DisplayAlert("خروجی کاتالوگ",
                    "نام، قیمت، تصویر و وضعیت موجودی کالاها در یک فایل HTML قابل اشتراک قرار می‌گیرند. ادامه می‌دهید؟",
                    "ساخت کاتالوگ", "انصراف");
                if (!approved) return;
                var htmlFile = await StoreCatalogExporter.CreateAsync(storeName.Text ?? "", products);
                await Share.Default.RequestAsync(new ShareFileRequest
                {
                    Title = "اشتراک کاتالوگ فروشگاه",
                    File = new ShareFile(htmlFile)
                });
            }
            catch (Exception ex) { await DisplayAlert("خطای کاتالوگ", ex.Message, "باشه"); }
        };
        // Category administration is centralized in the main Settings tab.
        var newCategory = new Entry { Placeholder = "نام دسته‌بندی جدید", TextColor = Colors.Black };
        var categoryPicker = new Picker { Title = "انتخاب دسته‌بندی برای تغییر نام", TextColor = Colors.Black };
        var renamedCategory = new Entry { Placeholder = "نام جدید دسته‌بندی", TextColor = Colors.Black };
        var categoryStatus = new Label { TextColor = Color.FromArgb("#425466") };
        async Task ReloadCategoriesAsync()
        {
            var selectedId=(categoryPicker.SelectedItem as ProductCategory)?.Id;
            var categories=await db.GetCategoriesAsync();
            categoryPicker.ItemsSource=null;
            categoryPicker.ItemDisplayBinding=new Binding(nameof(ProductCategory.Name));
            categoryPicker.ItemsSource=categories;
            categoryPicker.SelectedItem=categories.FirstOrDefault(x=>x.Id==selectedId);
        }
        var addCategory = new Button { Text = "افزودن دسته‌بندی", BackgroundColor = Color.FromArgb("#087F70"), TextColor = Colors.White };
        addCategory.Clicked += async (_,_) =>
        {
            try
            {
                await db.AddCategoryAsync(newCategory.Text ?? "");
                newCategory.Text = "";
                await ReloadCategoriesAsync();
                categoryStatus.Text = "دسته‌بندی اضافه شد.";
            }
            catch (Exception ex) { await DisplayAlert("دسته‌بندی", ex.Message, "باشه"); }
        };
        var renameCategory = new Button { Text = "تغییر نام دسته‌بندی", BackgroundColor = Color.FromArgb("#2457C5"), TextColor = Colors.White };
        renameCategory.Clicked += async (_,_) =>
        {
            if (categoryPicker.SelectedItem is not ProductCategory selected)
            {
                await DisplayAlert("دسته‌بندی","ابتدا یک دسته‌بندی انتخاب کنید.","باشه");
                return;
            }
            try
            {
                await db.RenameCategoryAsync(selected.Id,renamedCategory.Text ?? "");
                renamedCategory.Text = "";
                await ReloadCategoriesAsync();
                categoryStatus.Text = "نام دسته‌بندی و دسته کالاهای وابسته به‌روزرسانی شد.";
            }
            catch (Exception ex) { await DisplayAlert("دسته‌بندی",ex.Message,"باشه"); }
        };
        Appearing += async (_,_) => await ReloadCategoriesAsync();
        Content = new ScrollView { Content = new VerticalStackLayout
        {
            Padding = new Thickness(20), Spacing = 15,
            Children = {
                new Label { Text = "تنظیمات برنامه", FontSize = 26, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#172B4D") },
                new Label { Text = "اطلاعات فروشگاه", TextColor = Color.FromArgb("#172B4D"), FontAttributes = FontAttributes.Bold },
                storeName, cashierName, cashierShift,
                new Label { Text = "مالیات فروش", TextColor = Color.FromArgb("#172B4D"), FontAttributes = FontAttributes.Bold },
                taxRate, currency, theme, save,
                new Label { Text = "کاتالوگ فروشگاه", TextColor = Color.FromArgb("#172B4D"), FontAttributes = FontAttributes.Bold },
                exportCatalog,
                new Label { Text = "مدیریت دسته‌بندی محصولات", FontSize = 20, TextColor = Color.FromArgb("#172B4D"), FontAttributes = FontAttributes.Bold },
                newCategory, addCategory, categoryPicker, renamedCategory, renameCategory, categoryStatus,
                new Label { Text = "تنظیمات کاربری", TextColor = Color.FromArgb("#172B4D"), FontAttributes = FontAttributes.Bold },
                account, backup, note
            }
        }};
        _ = LoadAsync();
        async Task LoadAsync()
        {
            storeName.Text = await db.GetSettingAsync("ui.storeName") ?? "";
            cashierName.Text = await db.GetSettingAsync("ui.cashierName") ?? "";
            cashierShift.Text = await db.GetSettingAsync("ui.cashierShift") ?? "";
            taxRate.Text = await db.GetSettingAsync("sales.taxRatePercent") ?? "0";
            currency.SelectedIndex = (await db.GetSettingAsync("ui.currency")) == "ریال" ? 1 : 0;
            Money.SetUnit(currency.SelectedItem?.ToString());
            var t = await db.GetSettingAsync("ui.theme");
            theme.SelectedIndex = t == "تیره" ? 1 : t == "سیستم" ? 2 : 0;
        }
    }
}
