using AdvancedShoppingApp.Services;
using Microsoft.Extensions.Logging;
using ZXing.Net.Maui.Controls;

namespace AdvancedShoppingApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>().UseBarcodeReader();
#if DEBUG
        builder.Logging.AddDebug();
#endif
        builder.Services.AddSingleton<SubscriptionService>();
        builder.Services.AddSingleton<StoreDatabase>();
        builder.Services.AddSingleton<MainPage>();
        return builder.Build();
    }
}