namespace AdvancedShoppingApp.Services;

public static class VoiceInput
{
    public static async Task<string?> RecognizePersianAsync()
    {
#if ANDROID
        var activity=Microsoft.Maui.ApplicationModel.Platform.CurrentActivity
            ?? throw new InvalidOperationException("پنجره اندروید در دسترس نیست.");
        const int requestCode=7813;
        var completion=new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnResult(int code, Android.App.Result status, Android.Content.Intent? data)
        {
            if(code!=requestCode)return;
            try
            {
                var items=data?.GetStringArrayListExtra(Android.Speech.RecognizerIntent.ExtraResults);
                completion.TrySetResult(status==Android.App.Result.Ok ? items?.FirstOrDefault() : null);
            }
            catch(Exception ex) {completion.TrySetException(ex);}
        }
        MainActivity.VoiceRecognitionResult+=OnResult;
        try
        {
            var intent=new Android.Content.Intent(Android.Speech.RecognizerIntent.ActionRecognizeSpeech);
            intent.PutExtra(Android.Speech.RecognizerIntent.ExtraLanguageModel,Android.Speech.RecognizerIntent.LanguageModelFreeForm);
            intent.PutExtra(Android.Speech.RecognizerIntent.ExtraLanguage,"fa-IR");
            intent.PutExtra(Android.Speech.RecognizerIntent.ExtraPrompt,"نام و تعداد کالا را بگویید");
            if(intent.ResolveActivity(activity.PackageManager)==null)
                throw new NotSupportedException("برنامه تشخیص گفتار روی این گوشی نصب نیست.");
            activity.StartActivityForResult(intent,requestCode);
            return await completion.Task;
        }
        finally {MainActivity.VoiceRecognitionResult-=OnResult;}
#else
        throw new NotSupportedException("ثبت گفتار فعلاً فقط روی اندروید قابل استفاده است؛ فرمان متنی روی ویندوز فعال است.");
#endif
    }
}
