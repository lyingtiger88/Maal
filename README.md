# MAAL | مال

**Choose your language / انتخاب زبان:** [English](#english) · [فارسی](#فارسی)

---

## English

**MAAL** is an offline-first shop management and point-of-sale (POS) application for Windows and Android. It is designed to help small retailers manage products, inventory, sales, and business reports in one place.

### Planned features

- Product catalog with grid and list views.
- Product search by name, SKU, barcode, or QR code.
- Stock intake and stock adjustments.
- Sales invoices with the cost and selling price recorded for each item.
- Daily, monthly, and yearly sales and profit reports.
- Local-first data storage with SQLite.
- An architecture designed to support multi-device synchronization in a future release.

### Timed subscription

The repository now includes a subscription gate service:

- **Debug builds:** 5-minute test period.
- **Release builds:** 40-day subscription period.
- After expiry, the intended behavior is read-only access: existing information remains viewable, while data-changing operations must be blocked.
- The service provides Persian and English expiry messages and stores its trial state using .NET MAUI SecureStorage.

The subscription service and integration guide are available in [docs/SUBSCRIPTION.md](docs/SUBSCRIPTION.md). The service still needs to be connected to the app startup, screens, and database write methods when the MAUI application structure is added.

### Development status

MAAL is at an early stage of development. The repository currently includes the initial product and subscription models, the subscription service, and integration documentation. The complete .NET MAUI user interface, database services, checkout workflow, reports, barcode scanning, and synchronization are planned for subsequent milestones.

### Planned platforms

- Windows
- Android

### Development requirements

- .NET 8 SDK (or the SDK version selected for the project).
- .NET MAUI workload for the target platform.

---

## فارسی

**مال (MAAL)** یک نرم‌افزار مدیریت فروشگاه و صندوق فروش (POS) با رویکرد آفلاین‌محور است که برای ویندوز و اندروید طراحی شده است. هدف آن کمک به فروشگاه‌ها برای مدیریت یکپارچه کالاها، موجودی انبار، فروش و گزارش‌های مالی است.

### امکانات برنامه

- ثبت و مدیریت کالاها با نمایش فهرستی و شبکه‌ای.
- جست‌وجوی کالا بر اساس نام، کد کالا (SKU)، بارکد یا QR Code.
- ثبت ورود کالا و اصلاح موجودی انبار.
- صدور فاکتور فروش همراه با ثبت قیمت خرید و قیمت فروش هر قلم.
- گزارش فروش و سود به‌صورت روزانه، ماهانه و سالانه.
- ذخیره‌سازی محلی اطلاعات با استفاده از SQLite و امکان کار آفلاین.
- طراحی ساختار نرم‌افزار با قابلیت توسعه برای همگام‌سازی اطلاعات بین چند دستگاه در نسخه‌های آینده.

### سیستم اشتراک زمان‌دار

زیرساخت اولیه کنترل اشتراک به مخزن اضافه شده است:

- **نسخه Debug:** پنج دقیقه مهلت آزمایشی برای تست.
- **نسخه Release:** چهل روز مهلت اشتراک.
- پس از پایان مهلت، برنامه باید در حالت فقط‌خواندنی باقی بماند؛ مشاهده اطلاعات قبلی مجاز است، اما ثبت، ویرایش، حذف، فروش و تغییر موجودی باید مسدود شوند.
- سرویس، پیام انقضای فارسی و انگلیسی دارد و وضعیت آزمایشی را با MAUI SecureStorage ذخیره می‌کند.

راهنمای اتصال سرویس به برنامه در فایل [docs/SUBSCRIPTION.md](docs/SUBSCRIPTION.md) قرار دارد. از آنجا که ساختار پروژه MAUI، صفحات و سرویس پایگاه داده هنوز در مخزن وجود ندارند، اتصال نهایی این کنترل به رابط کاربری و تمام عملیات نوشتن در مرحله بعد انجام می‌شود.

### وضعیت توسعه

پروژه مال در مراحل ابتدایی توسعه قرار دارد. در وضعیت فعلی مخزن، مدل اولیه اطلاعات کالا و اشتراک، سرویس کنترل اشتراک و راهنمای یکپارچه‌سازی قرار داده شده‌اند. رابط کاربری کامل مبتنی بر .NET MAUI، سرویس‌های پایگاه داده، فرایند فروش و صدور فاکتور، گزارش‌ها، اسکن بارکد و همگام‌سازی اطلاعات در مراحل بعدی توسعه خواهند یافت.

### سیستم‌عامل‌های هدف

- ویندوز
- اندروید

### پیش‌نیازهای توسعه

- بسته توسعه‌دهندگان .NET 8 SDK یا نسخه انتخاب‌شده برای پروژه.
- نصب و راه‌اندازی MAUI Workload متناسب با سیستم‌عامل هدف.

---

**MAAL — مدیریت ساده‌تر فروشگاه، از کالا تا فروش.**
