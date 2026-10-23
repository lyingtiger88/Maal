using AdvancedShoppingApp.Services;

namespace AdvancedShoppingApp;

public sealed class SettingsPage : ContentPage
{
    public SettingsPage(StoreDatabase db, MainPage sales)
    {
        Title = "تنظیمات";
        FlowDirection = FlowDirection.RightToLeft;
        BackgroundColor = Color.FromArgb("#F4F7FB");
        var storeName = new Entry { Placeholder = "نام فروشگاه", TextColor = Colors.Black };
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
            await db.SetSettingAsync("ui.storeName", storeName.Text?.Trim() ?? "");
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
        Content = new ScrollView { Content = new VerticalStackLayout
        {
            Padding = new Thickness(20), Spacing = 15,
            Children = {
                new Label { Text = "تنظیمات برنامه", FontSize = 26, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#172B4D") },
                new Label { Text = "اطلاعات فروشگاه", TextColor = Color.FromArgb("#172B4D"), FontAttributes = FontAttributes.Bold },
                storeName, currency, theme, save,
                new Label { Text = "تنظیمات کاربری", TextColor = Color.FromArgb("#172B4D"), FontAttributes = FontAttributes.Bold },
                account, backup, note
            }
        }};
        _ = LoadAsync();
        async Task LoadAsync()
        {
            storeName.Text = await db.GetSettingAsync("ui.storeName") ?? "";
            currency.SelectedIndex = (await db.GetSettingAsync("ui.currency")) == "ریال" ? 1 : 0;
            Money.SetUnit(currency.SelectedItem?.ToString());
            var t = await db.GetSettingAsync("ui.theme");
            theme.SelectedIndex = t == "تیره" ? 1 : t == "سیستم" ? 2 : 0;
        }
    }
}
