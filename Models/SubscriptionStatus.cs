namespace Maal.Models;

public enum SubscriptionState
{
    Active,
    Expired,
    StorageUnavailable,
    ClockTamperingDetected,
    InvalidStoredState
}

public sealed record SubscriptionStatus(
    SubscriptionState State,
    bool IsTestMode,
    DateTimeOffset? ExpiresAtUtc,
    TimeSpan Remaining)
{
    public bool CanWrite => State == SubscriptionState.Active;

    public bool IsExpired => State == SubscriptionState.Expired;

    public string GetMessage(string languageCode = "fa")
    {
        var isPersian = languageCode.StartsWith("fa", StringComparison.OrdinalIgnoreCase);

        return State switch
        {
            SubscriptionState.Active => string.Empty,
            SubscriptionState.Expired => isPersian
                ? "اشتراک منقضی شده است؛ لطفاً خریداری کنید."
                : "Your subscription has expired. Please purchase a subscription.",
            SubscriptionState.StorageUnavailable => isPersian
                ? "امکان بررسی وضعیت اشتراک وجود ندارد. لطفاً اتصال و تنظیمات دستگاه را بررسی کنید."
                : "The subscription status could not be verified. Please check the device and try again.",
            SubscriptionState.ClockTamperingDetected => isPersian
                ? "تغییر غیرمجاز تاریخ یا ساعت دستگاه شناسایی شد. برای فعال‌سازی مجدد با پشتیبانی تماس بگیرید."
                : "An unexpected device clock change was detected. Contact support to reactivate the app.",
            SubscriptionState.InvalidStoredState => isPersian
                ? "اطلاعات اشتراک معتبر نیست. لطفاً با پشتیبانی تماس بگیرید."
                : "The subscription data is invalid. Please contact support.",
            _ => isPersian
                ? "دسترسی نوشتن در حال حاضر امکان‌پذیر نیست."
                : "Write access is currently unavailable."
        };
    }
}
