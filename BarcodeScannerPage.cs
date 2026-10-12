#if ANDROID
using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;
#endif

namespace AdvancedShoppingApp;

public sealed class BarcodeScannerPage : ContentPage
{
    private readonly TaskCompletionSource<string?> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _finished;

    public Task<string?> Result => _result.Task;

    public BarcodeScannerPage()
    {
        Title = "اسکن QR و بارکد";
        BackgroundColor = Color.FromArgb("#101820");
#if ANDROID
        var camera = new CameraBarcodeReaderView
        {
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill,
            Options = new BarcodeReaderOptions
            {
                Formats = BarcodeFormats.All,
                AutoRotate = true,
                Multiple = false
            }
        };
        camera.BarcodesDetected += (_, e) =>
        {
            var value = e.Results?.FirstOrDefault()?.Value;
            if (string.IsNullOrWhiteSpace(value)) return;
            MainThread.BeginInvokeOnMainThread(async () => await FinishAsync(value));
        };
        var close = new Button
        {
            Text = "لغو اسکن",
            TextColor = Colors.White,
            BackgroundColor = Color.FromArgb("#2457C5"),
            Margin = new Thickness(16)
        };
        close.Clicked += async (_, _) => await FinishAsync(null);
        Content = new Grid
        {
            RowDefinitions = { new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) },
            Children = { camera, close }
        };
        Grid.SetRow(close, 1);
#else
        var close = new Button { Text = "بستن" };
        close.Clicked += async (_, _) => await FinishAsync(null);
        Content = new VerticalStackLayout
        {
            Padding = new Thickness(24),
            Children = { new Label { Text = "اسکن دوربین فقط در اندروید فعال است.", TextColor = Colors.White }, close }
        };
#endif
    }

    protected override bool OnBackButtonPressed()
    {
        _ = FinishAsync(null);
        return true;
    }

    private async Task FinishAsync(string? value)
    {
        if (_finished) return;
        _finished = true;
        _result.TrySetResult(value);
        try { await Navigation.PopModalAsync(); }
        catch { /* Modal may already have been dismissed. */ }
    }
}
