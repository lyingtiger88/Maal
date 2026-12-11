using AdvancedShoppingApp.Services;
using ZXing.Net.Maui.Controls;

namespace AdvancedShoppingApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>().UseBarcodeReader();
        builder.Services.AddSingleton<SubscriptionService>();
        builder.Services.AddSingleton<StoreDatabase>();
        builder.Services.AddSingleton<MainPage>();
        return builder.Build();
    }
}