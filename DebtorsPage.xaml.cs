using AdvancedShoppingApp.Services;
using System.Globalization;
using System.Text;

namespace AdvancedShoppingApp;

public partial class DebtorsPage : ContentPage
{
    private readonly StoreDatabase _database;

    public DebtorsPage(StoreDatabase database)
    {
        InitializeComponent();
        _database = database;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshAsync();
    }

    private async void OnRefreshClicked(object sender, EventArgs e) => await RefreshAsync();

    private async Task RefreshAsync()
    {
        try
        {
            var debtors = await _database.GetDebtorsAsync();
            DebtorsView.ItemsSource = debtors;
            var total = debtors.Sum(d => d.TotalDebt);
            TotalDebtLabel.Text = $"مجموع بدهی: {ToPersianDigits(total.ToString("N0", CultureInfo.InvariantCulture))} تومان";
        }
        catch (Exception ex)
        {
            await DisplayAlert("خطا", ex.Message, "باشه");
        }
    }

    private static string ToPersianDigits(string value) =>
        value.Replace('0', '۰').Replace('1', '۱').Replace('2', '۲').Replace('3', '۳')
             .Replace('4', '۴').Replace('5', '۵').Replace('6', '۶').Replace('7', '۷')
             .Replace('8', '۸').Replace('9', '۹');
}