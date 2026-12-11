using Maal.Data;
using Maal.Services;

namespace Maal;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>();

        builder.Services.AddSingleton<SubscriptionService>();
        builder.Services.AddSingleton<ProductDatabase>();
        builder.Services.AddSingleton<MainPage>();

        return builder.Build();
    }
}
