# MAAL | مال — مدیریت فروشگاه

**زبان اصلی این صفحه: فارسی | English below**

برنامه فروشگاهی برای **ویندوز و اندروید** با هدف مدیریت کالا و موجودی، ثبت فروش و فاکتور، محاسبه سود و همگام‌سازی اطلاعات بین دستگاه‌ها. برنامه با رویکرد «اول آفلاین» طراحی می‌شود تا عملیات پایه بدون اینترنت هم قابل انجام باشد.

## وضعیت فعلی پروژه

این مخزن در مرحله ساخت نسخه اولیه (MVP) است. کدهای پایه رابط کاربری، مدل‌های داده و ذخیره‌سازی محلی اضافه شده‌اند؛ اما هنوز باید روی ویندوز و اندروید بیلد و آزمایش شوند. این نسخه را فعلاً برای حسابداری یا فروش واقعی استفاده نکنید.

### قابلیت‌های پیاده‌سازی‌شده در کد اولیه
- ثبت کالا با نام، کد داخلی، بارکد یا مقدار QR
- ثبت موجودی اولیه، قیمت پایه و قیمت فروش
- جستجوی کالا بر اساس نام و کدها
- نمایش کالاها به شکل ماتریسی یا لیستی
- ثبت فروش تک‌قلمی با بررسی موجودی و شماره فاکتور
- ذخیره قیمت فروش و بهای تمام‌شده در زمان فروش
- گزارش اولیه فروش و سود ناخالص روزانه، ماهانه و سالانه
- جلوگیری اولیه از ثبت کد داخلی، بارکد و QR تکراری
- پذیرش ارقام فارسی و عربی در فیلدهای تعداد و قیمت
- ذخیره محلی اطلاعات با SQLite
- کنترل اشتراک زمان‌دار: پنج دقیقه در Debug برای تست و چهل روز در Release
- پس از انقضای اشتراک، عملیات تغییردهنده اطلاعات در لایه دیتابیس مسدود می‌شود و اطلاعات قبلی قابل مشاهده می‌ماند
- گردش‌کار GitHub Actions برای ساخت نسخه ویندوز x64 در دو حالت Debug و Release و ساخت APK اندروید با .NET 10

### قابلیت‌های برنامه‌ریزی‌شده
- فاکتور چندقلمی، تاریخچه فاکتورها و چاپ/PDF
- ثبت خرید، ورود کالا، مرجوعی، تخفیف و هزینه‌های فروشگاه
- اسکن بارکد و QR با دوربین اندروید و بارکدخوان USB/Bluetooth
- پشتیبان‌گیری و بازیابی اطلاعات
- کار مستقل در اندروید و همگام‌سازی با ویندوز از طریق شبکه محلی یا اینترنت
- مدیریت تعارض‌ها و جلوگیری از ثبت تکراری فروش هنگام همگام‌سازی

## فناوری‌ها
- **C# و .NET MAUI 9**
- **SQLite** برای ذخیره‌سازی محلی
- هدف‌ها: Windows و Android

## پیش‌نیازها
- .NET 10 SDK
- نصب workloadهای لازم برای MAUI و پلتفرم هدف
- برای ساخت نسخه ویندوز: محیط سازگار ویندوز و ابزارهای توسعه لازم
- برای ساخت نسخه اندروید: Android SDK و ابزارهای موردنیاز MAUI

## شروع توسعه

ابتدا وضعیت SDK و workloadها را بررسی کنید:

```bash
dotnet --info
dotnet workload list
```

در صورت نیاز به نصب workload مربوط به MAUI:

```bash
dotnet workload install maui
```

بازیابی وابستگی‌ها و ساخت پروژه برای ویندوز:

```bash
dotnet restore
dotnet build -f net10.0-windows10.0.19041.0
```

ساخت پروژه برای اندروید:

```bash
dotnet build -f net10.0-android
```

دستورها به نصب بودن SDK، workloadها و ابزارهای پلتفرم وابسته‌اند. بیلد خودکار در GitHub Actions نیز تنظیم شده است؛ پس از موفقیت اجرای workflow ویندوز، فایل‌های MAAL-Windows-Debug-x64 و MAAL-Windows-Release-x64 را از بخش Actions → اجرای Build MAAL for Windows → Artifacts دریافت کنید. نسخه Debug دارای مهلت پنج‌دقیقه‌ای آزمایشی است؛ نسخه Release مهلت چهل‌روزه دارد. APK اندروید نیز از workflow جداگانه Build Android APK دریافت می‌شود.

## اتصال به زر

اتصال مال به زر از مسیر **تنظیمات ← اتصال به زر** پیکربندی می‌شود.

- دریافت کاتالوگ کالا و snapshot موجودی یک انبار مشخص؛
- تطبیق خودکار کالا با SKU یا بارکد یکتا و امکان ثبت تطبیق دستی برای کالاهای بدون تطبیق؛
- ذخیره فروش‌های جدید در صف محلی و ارسال فوری/دوره‌ای هنگام دسترسی به API؛
- ثبت فروش نقدی و کارت‌خوان در زر با فاکتور، گردش موجودی و سند حسابداری؛
- جلوگیری از ثبت تکراری با شناسه خارجی پایدار و هش محتوای فاکتور؛
- نگهداری توکن در SecureStorage و محدود کردن ارسال به شرکت و انبار متصل‌شده.

برای ارسال فروش، اتصال زر باید مجوز `sales.write` را همراه با مجوزهای کاتالوگ و موجودی و یک انبار مشخص داشته باشد. فروش نسیه، مرجوعی و بازپرداخت هنوز در محدوده توسعه بعدی هستند. ارتباط بین دستگاه‌ها به API قابل دسترس روی HTTPS نیاز دارد.

## به‌روزرسانی کم‌حجم ویندوز

از بیلدهای جدید، در صورت کوچک‌تر بودن اختلاف فایل‌ها، کنار بسته کامل یک فایل `MAAL-Windows-MiniUpdate.zip` نیز منتشر می‌شود. این بسته فقط فایل‌های تغییرکرده را دارد. برای راهنما و محدودیت سازگاری، [راهنمای Mini Update](docs/MINI-UPDATES.md) را ببینید.

## نقشه راه
برای جزئیات مرحله‌های توسعه، فایل [نقشه راه](docs/ROADMAP.md) را ببینید. چک‌لیست آزمون دستی در [راهنمای آزمون](docs/TESTING.md) قرار دارد.

## مشارکت و گزارش مشکل
برای گزارش خطا یا پیشنهاد قابلیت، یک Issue در همین مخزن ثبت کنید. پیش از استفاده عملی، صحت محاسبات، پشتیبان‌گیری و رفتار همگام‌سازی باید با آزمون‌های واقعی بررسی شود.

---

# English

An offline-first retail inventory and point-of-sale application for **Windows and Android**. The project aims to manage products, stock, sales invoices, profit reports, and synchronization between devices.

## Current status

The repository is at the initial MVP stage. Basic UI, data models, and local persistence have been added, but the app still needs to be built and tested on Windows and Android. Do not use this early version for live sales or accounting yet.

### Implemented in the initial code
- Product entry with name, SKU, barcode, or QR value
- Opening stock, base cost, and selling price
- Product lookup by name or code
- Grid and list product views
- Single-item checkout with stock validation and invoice number
- Sale-time capture of unit cost and selling price
- Basic daily, monthly, and yearly sales/gross-profit summaries
- Basic duplicate validation for SKU, barcode, and QR values
- Persian and Arabic digit normalization for numeric fields
- Five-minute Debug trial and forty-day Release subscription period
- After expiry, database write operations are blocked while existing records remain readable
- GitHub Actions workflows for Windows x64 Debug/Release packages and the Android APK
- Local SQLite persistence

### Planned
- Multi-line invoices, invoice history, printing, and PDF export
- Purchasing, stock receipts, returns, discounts, and operating expenses
- Android camera scanning and USB/Bluetooth barcode scanner support
- Backup and restore
- Standalone Android operation and sync with Windows over local network or internet
- Conflict handling and idempotent synchronization

## Technology
- **C# and .NET MAUI 9**
- **SQLite** local persistence
- Targets: Windows and Android

## Requirements and build

Install the .NET 10 SDK and the MAUI workloads required for your target platform.

```bash
dotnet --info
dotnet workload list
dotnet workload install maui
dotnet restore
dotnet build -f net10.0-windows10.0.19041.0
dotnet build -f net10.0-android
```

Build commands depend on the installed SDK, workloads, and platform tools. GitHub Actions publishes MAAL-Windows-Debug-x64 (five-minute test subscription) and MAAL-Windows-Release-x64 (forty-day subscription) as separate Windows artifacts. The Android APK is produced by its separate workflow.

See [ROADMAP.md](docs/ROADMAP.md) for the development plan and [TESTING.md](docs/TESTING.md) for the manual acceptance checklist.

## اشتراک و محدودیت نسخه آزمایشی | Subscription

- **Debug:** مهلت آزمایشی پنج دقیقه از اولین اجرای برنامه.
- **Release:** مهلت اشتراک چهل روز از اولین اجرای برنامه.
- پس از انقضا، مشاهده اطلاعات مجاز است اما تمام متدهای تغییردهنده داده در `StoreDatabase` کنترل اشتراک را بررسی می‌کنند.
- پیام انقضا: «اشتراک منقضی شده است؛ لطفاً خریداری کنید.»
- This is an offline client-side trial gate. For commercial licensing, add a server-issued signed license and periodic server validation; local-only checks cannot fully prevent reinstall or device manipulation.

