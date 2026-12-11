using AdvancedShoppingApp.Services;

namespace AdvancedShoppingApp;

public sealed class WelcomePage : ContentPage
{
    private readonly StoreDatabase _db;
    private readonly MainPage _sales;
    private readonly Entry _username = new() { Placeholder = "نام کاربری", TextColor = Colors.Black };
    private readonly Entry _password = new() { Placeholder = "رمز عبور", IsPassword = true, TextColor = Colors.Black };
    private readonly CheckBox _offline = new() { Color = Color.FromArgb("#087F70") };
    private readonly Label _message = new() { TextColor = Color.FromArgb("#9A3412") };

    public WelcomePage(StoreDatabase db, MainPage sales)
    {
        _db = db; _sales = sales;
        Title = "ورود به فروشگاه";
        FlowDirection = FlowDirection.RightToLeft;
        BackgroundColor = Color.FromArgb("#F4F7FB");
        var login = new Button { Text = "ورود", BackgroundColor = Color.FromArgb("#2457C5"), TextColor = Colors.White };
        login.Clicked += LoginClicked;
        var create = new Button { Text = "ساخت حساب کاربری", BackgroundColor = Color.FromArgb("#087F70"), TextColor = Colors.White };
        create.Clicked += async (_, _) => await Navigation.PushAsync(new RegisterPage(_db, _sales));
        var offline = new Button { Text = "ادامه بدون حساب (آفلاین)", BackgroundColor = Color.FromArgb("#334155"), TextColor = Colors.White };
        offline.Clicked += OfflineClicked;
        Content = new ScrollView { Content = new VerticalStackLayout
        {
            Padding = new Thickness(22, 36), Spacing = 15,
            Children =
            {
                new Label { Text = "خوش آمدید", FontSize = 27, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#172B4D") },
                new Label { Text = "حساب در این نسخه فقط روی همین دستگاه ساخته می‌شود و حساب اینترنتی نیست.", TextColor = Color.FromArgb("#425466") },
                _username, _password, login, create,
                new HorizontalStackLayout { Spacing = 10, Children = { _offline, new Label { Text = "از پایگاه داده آفلاین استفاده می‌کنم", TextColor = Color.FromArgb("#172B4D"), VerticalOptions = LayoutOptions.Center } } },
                offline, _message
            }
        }};
    }

    private async void LoginClicked(object? sender, EventArgs e)
    {
        try
        {
            if (!await _db.VerifyAccountAsync(_username.Text ?? "", _password.Text ?? ""))
            {
                _message.Text = "نام کاربری یا رمز عبور اشتباه است.";
                return;
            }
            // Remember successful first login on this installation.
            await _db.SetSettingAsync("startup.mode", "account");
            await _db.SetSettingAsync("startup.completed", "true");
            Application.Current!.MainPage = App.CreateHomePage(_db, _sales);
        }
        catch (Exception ex) { _message.Text = ex.Message; }
    }

    private async void OfflineClicked(object? sender, EventArgs e)
    {
        if (!_offline.IsChecked)
        {
            _message.Text = "برای ادامه آفلاین، گزینه پایگاه داده آفلاین را علامت بزنید.";
            return;
        }
        await _db.SetSettingAsync("startup.mode", "offline");
        await _db.SetSettingAsync("startup.completed", "true");
        Application.Current!.MainPage = App.CreateHomePage(_db, _sales);
    }
}

public sealed class RegisterPage : ContentPage
{
    public RegisterPage(StoreDatabase db, MainPage sales)
    {
        Title = "ساخت حساب";
        FlowDirection = FlowDirection.RightToLeft;
        BackgroundColor = Color.FromArgb("#F4F7FB");
        var displayName = new Entry { Placeholder = "نام نمایشی", TextColor = Colors.Black };
        var username = new Entry { Placeholder = "نام کاربری (حداقل ۳ کاراکتر)", TextColor = Colors.Black };
        var password = new Entry { Placeholder = "رمز عبور (حداقل ۸ کاراکتر)", IsPassword = true, TextColor = Colors.Black };
        var confirm = new Entry { Placeholder = "تکرار رمز عبور", IsPassword = true, TextColor = Colors.Black };
        var error = new Label { TextColor = Color.FromArgb("#9A3412") };
        var button = new Button { Text = "ایجاد حساب و ورود", BackgroundColor = Color.FromArgb("#087F70"), TextColor = Colors.White };
        button.Clicked += async (_, _) =>
        {
            if (password.Text != confirm.Text) { error.Text = "تکرار رمز عبور مطابقت ندارد."; return; }
            try
            {
                await db.CreateLocalAccountAsync(username.Text ?? "", displayName.Text ?? "", password.Text ?? "");
                await db.SetSettingAsync("startup.completed", "true");
                Application.Current!.MainPage = App.CreateHomePage(db, sales);
            }
            catch (Exception ex) { error.Text = ex.Message; }
        };
        Content = new ScrollView { Content = new VerticalStackLayout
        {
            Padding = new Thickness(22, 30), Spacing = 14,
            Children = { new Label { Text = "ایجاد حساب محلی", TextColor = Color.FromArgb("#172B4D"), FontSize = 25, FontAttributes = FontAttributes.Bold },
                displayName, username, password, confirm, button, error }
        }};
    }
}
