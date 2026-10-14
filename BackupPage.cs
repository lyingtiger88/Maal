using AdvancedShoppingApp.Services;

namespace AdvancedShoppingApp;

public sealed class BackupPage : ContentPage
{
    private readonly StoreDatabase _database;
    private readonly Label _status = new()
    {
        Text = "قبل از نصب نسخه جدید، پشتیبان را در خارج از برنامه ذخیره کنید.",
        TextColor = Color.FromArgb("#425466"),
        FontSize = 14
    };

    public BackupPage(StoreDatabase database)
    {
        _database = database;
        Title = "پشتیبان‌گیری و بازیابی";
        FlowDirection = FlowDirection.RightToLeft;
        BackgroundColor = Color.FromArgb("#F4F7FB");

        var backup = new Button { Text = "ایجاد و اشتراک‌گذاری نسخه پشتیبان", BackgroundColor = Color.FromArgb("#087F70"), TextColor = Colors.White };
        backup.Clicked += OnBackupClicked;
        var restore = new Button { Text = "انتخاب فایل و بازیابی اطلاعات", BackgroundColor = Color.FromArgb("#2457C5"), TextColor = Colors.White };
        restore.Clicked += OnRestoreClicked;

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(20),
                Spacing = 18,
                Children =
                {
                    new Label { Text = "حفاظت از اطلاعات فروشگاه", FontSize = 22, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#172B4D") },
                    new Label { Text = "پشتیبان ZIP شامل محصولات، موجودی، فروش‌ها، فاکتورها، تنظیمات و حساب‌های محلی و فایل‌های صادرشده فاکتور است. فایل را در Downloads، فضای ابری یا دستگاه دیگری نگه دارید. حذف برنامه ممکن است فایل‌های داخلی را پاک کند.", TextColor = Color.FromArgb("#425466") },
                    backup,
                    restore,
                    _status,
                    new Label { Text = "هشدار: بازیابی، داده‌های کنونی را جایگزین می‌کند. پیش از بازیابی از اطلاعات فعلی پشتیبان بگیرید و هیچ فروش یا ثبت کالایی را هم‌زمان انجام ندهید.", TextColor = Color.FromArgb("#9A3412") }
                }
            }
        };
    }

    private async void OnBackupClicked(object? sender, EventArgs e)
    {
        try
        {
            _status.Text = "در حال ساخت نسخه پشتیبان...";
            var file = await _database.CreateFullBackupAsync();
            _status.Text = "نسخه پشتیبان بررسی و ساخته شد. آن را در خارج از برنامه ذخیره کنید.";
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "ذخیره نسخه پشتیبان فروشگاه",
                File = new ShareFile(file)
            });
        }
        catch (Exception ex) { await DisplayAlert("خطای پشتیبان‌گیری", ex.Message, "باشه"); }
    }

    private async void OnRestoreClicked(object? sender, EventArgs e)
    {
        try
        {
            var selected = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "فایل پشتیبان ZIP یا DB3 را انتخاب کنید" });
            if (selected is null) return;
            var confirm = await DisplayAlert("تأیید بازیابی",
                "تمام کالاها و فروش‌های فعلی با اطلاعات فایل انتخاب‌شده جایگزین می‌شوند. ادامه می‌دهید؟",
                "بله، بازیابی", "انصراف");
            if (!confirm) return;

            // Android content:// URIs are not filesystem paths: copy picker stream first.
            var extension = selected.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ? ".zip" : ".db3";
            var staged = Path.Combine(FileSystem.CacheDirectory, "restore-" + Guid.NewGuid().ToString("N") + extension);
            try
            {
                await using (var input = await selected.OpenReadAsync())
                await using (var output = File.Create(staged))
                    await input.CopyToAsync(output);
                _status.Text = "در حال بررسی سلامت فایل و بازیابی...";
                await _database.RestoreFullBackupAsync(staged);
                _status.Text = "بازیابی کامل شد. برنامه را کاملاً ببندید و دوباره اجرا کنید.";
                await DisplayAlert("بازیابی موفق", "اطلاعات بازیابی شد. برای بارگذاری تنظیمات و حساب، برنامه را کاملاً ببندید و دوباره باز کنید.", "باشه");
            }
            finally { if (File.Exists(staged)) File.Delete(staged); }
        }
        catch (Exception ex) { await DisplayAlert("بازیابی انجام نشد", ex.Message, "باشه"); }
    }
}
