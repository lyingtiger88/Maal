#if ANDROID
using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;
#endif

namespace AdvancedShoppingApp;

public sealed class BarcodeScannerPage : ContentPage
{
    private readonly TaskCompletionSource<string?> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly bool _numericOnly;
    private bool _finished;
#if ANDROID
    private readonly CameraBarcodeReaderView _camera;
    private readonly Label _status;
#endif
    public Task<string?> Result => _result.Task;

    public BarcodeScannerPage(bool numericOnly = true)
    {
        _numericOnly = numericOnly;
        Title = numericOnly ? "اسکن بارکد عددی" : "اسکن QR";
        BackgroundColor = Color.FromArgb("#101820");
#if ANDROID
        _camera = new CameraBarcodeReaderView
        {
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill,
            CameraLocation = CameraLocation.Rear,
            Options = new BarcodeReaderOptions
            {
                Formats = numericOnly ? BarcodeFormats.OneDimensional : BarcodeFormats.TwoDimensional,
                AutoRotate = true,
                Multiple = true
            }
        };
        _camera.BarcodesDetected += (_, e) =>
        {
            foreach (var item in e.Results)
            {
                var value = item.Value?.Trim();
                if (string.IsNullOrEmpty(value)) continue;
                if (_numericOnly && !value.All(c => c >= '0' && c <= '9')) continue;
                MainThread.BeginInvokeOnMainThread(async () => await FinishAsync(value));
                break;
            }
        };

        var preview = new Grid { HeightRequest = 330, BackgroundColor = Colors.Black };
        preview.Children.Add(_camera);

        // The frame is a visual aiming guide. ZXing 0.5.2 decodes the camera feed;
        // the frame does not crop input to a true region of interest.
        var guide = new Border
        {
            WidthRequest = 294,
            HeightRequest = numericOnly ? 130 : 230,
            Stroke = Color.FromArgb("#18DDBB"),
            StrokeThickness = 4,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = new CornerRadius(12) },
            BackgroundColor = Colors.Transparent,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            InputTransparent = true
        };
        preview.Children.Add(guide);

        _status = new Label
        {
            Text = numericOnly ? "خطوط بارکد را داخل کادر سبز نگه دارید؛ فقط عدد پذیرفته می‌شود." : "کد QR را داخل کادر قرار دهید.",
            TextColor = Colors.White,
            HorizontalTextAlignment = TextAlignment.Center,
            FontSize = 13
        };

        var cameraButton = MakeButton("تعویض دوربین", "#2457C5");
        cameraButton.Clicked += (_, _) =>
        {
            _camera.CameraLocation = _camera.CameraLocation == CameraLocation.Rear
                ? CameraLocation.Front : CameraLocation.Rear;
            _status.Text = _camera.CameraLocation == CameraLocation.Rear ? "دوربین پشت فعال شد." : "دوربین جلو فعال شد.";
        };
        var torchButton = MakeButton("چراغ", "#087F70");
        torchButton.Clicked += (_, _) => _camera.IsTorchOn = !_camera.IsTorchOn;
        var cancelButton = MakeButton("لغو", "#475569");
        cancelButton.Clicked += async (_, _) => await FinishAsync(null);

        var controls = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 8
        };
        controls.Children.Add(cameraButton);
        controls.Children.Add(torchButton);
        controls.Children.Add(cancelButton);
        Grid.SetColumn(cameraButton, 0);
        Grid.SetColumn(torchButton, 1);
        Grid.SetColumn(cancelButton, 2);

        Content = new VerticalStackLayout
        {
            Padding = new Thickness(12, 22),
            Spacing = 14,
            Children =
            {
                preview,
                _status,
                new Label { Text = "تنظیمات اسکن", TextColor = Colors.White, FontAttributes = FontAttributes.Bold },
                controls,
                new Label { Text = "برای نتیجه بهتر، دوربین را ثابت و بارکد را در نور کافی مقابل کادر نگه دارید.", TextColor = Color.FromArgb("#CBD5E1"), FontSize = 12 }
            }
        };
#else
        var close = MakeButton("بستن", "#2457C5");
        close.Clicked += async (_, _) => await FinishAsync(null);
        Content = new VerticalStackLayout
        {
            Padding = new Thickness(24),
            Children = { new Label { Text = "اسکن دوربین فقط در اندروید فعال است.", TextColor = Colors.White }, close }
        };
#endif
    }

    private static Button MakeButton(string text, string background) => new()
    {
        Text = text,
        BackgroundColor = Color.FromArgb(background),
        TextColor = Colors.White,
        FontSize = 12,
        Padding = new Thickness(6, 12)
    };

    protected override bool OnBackButtonPressed()
    {
        _ = FinishAsync(null);
        return true;
    }

    private async Task FinishAsync(string? value)
    {
        if (_finished) return;
        _finished = true;
#if ANDROID
        _camera.IsDetecting = false;
        _camera.IsTorchOn = false;
#endif
        _result.TrySetResult(value);
        try { await Navigation.PopModalAsync(); }
        catch { }
    }
}
