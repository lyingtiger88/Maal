using AdvancedShoppingApp.Services;
using Microsoft.Extensions.Logging;

namespace AdvancedShoppingApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
#if DEBUG
        builder.Logging.AddDebug();
#endif
        builder.Services.AddSingleton<StoreDatabase>();
        builder.Services.AddSingleton<MainPage>();
        return builder.Build();
    }
}