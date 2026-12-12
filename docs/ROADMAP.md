# نقشه راه توسعه | Development Roadmap

## مرحله ۱: نسخه اولیه آفلاین (MVP)
- [x] ساختار مشترک .NET MAUI برای ویندوز و اندروید
- [x] مدل‌های SQLite برای کالاها، فاکتورها و اقلام فروش
- [x] ثبت و جستجوی کالا با نام، کد داخلی، بارکد و مقدار QR
- [x] تغییر نمایش کالاها بین حالت ماتریسی و لیستی
- [x] فروش تک‌قلمی با کنترل موجودی و تولید شماره فاکتور
- [x] گزارش اولیه فروش، بهای تمام‌شده و سود ناخالص روزانه، ماهانه و سالانه
- [ ] تأیید بیلد خودکار ویندوز و اندروید و رفع خطاهای احتمالی
- [ ] اجرای چک‌لیست آزمون دستی روی هر دو پلتفرم ([راهنمای آزمون](TESTING.md))
- [x] جلوگیری اولیه از ثبت کد داخلی، بارکد یا QR تکراری
- [x] پشتیبانی از ارقام فارسی و عربی در فیلدهای تعداد و قیمت
- [x] افزودن گردش‌کار GitHub Actions برای بیلد .NET 9

## مرحله ۲: گردش‌کار فروشگاه
- [ ] فاکتور چندقلمی و تاریخچه/جزئیات فاکتورها
- [ ] ثبت فاکتور خرید و گردش ورود و خروج کالا
- [ ] مرجوعی، تخفیف، روش‌های پرداخت و هزینه‌های جاری
- [ ] چاپ فاکتور و خروجی PDF
- [ ] ویرایش کالا و محافظت از حذف ناخواسته
- [x] جلوگیری اولیه از کدهای تکراری در رابط ثبت کالا
- [ ] پشتیبان‌گیری، بازیابی و خروجی گرفتن از اطلاعات

## مرحله ۳: بارکد و QR
- [ ] پشتیبانی از بارکدخوان USB و Bluetooth
- [ ] اسکن بارکد و QR با دوربین اندروید
- [ ] تولید QR برای کالاهای بدون کد

## مرحله ۴: همگام‌سازی
- [ ] شناسه دستگاه، ثبت تغییرات و مدیریت تعارض‌ها
- [ ] جلوگیری از اعمال تکراری تغییرات هنگام همگام‌سازی
- [ ] سرویس همگام‌سازی در شبکه محلی
- [ ] API میزبانی‌شده اختیاری برای همگام‌سازی از راه دور
- [ ] نمایش وضعیت همگام‌سازی و صف تلاش مجدد در اندروید

## مرحله ۵: اتصال به اکوسیستم زر
- [x] اتصال امن MAAL به API اکوسیستم زر با کلید مستقل
- [x] دریافت کاتالوگ کالا و snapshot موجودی یک انبار مشخص
- [x] نگهداری توکن در SecureStorage و snapshot در SQLite محلی
- [x] نمایش وضعیت اتصال و آخرین همگام‌سازی در تنظیمات
- [x] تطبیق خودکار کالا با SKU/بارکد یکتای زر
- [x] صف آفلاین فروش با شناسه خارجی پایدار و ارسال idempotent فروش نقدی/کارت‌خوان به زر
- [x] ثبت فاکتور، خروج موجودی و سند حسابداری در زر
- [x] رابط نگاشت دستی کالاهای بدون تطبیق در تنظیمات مال
- [ ] نگاشت مشتری برای فروش نسیه، مرجوعی و بازنگاشت امن کالا
- [ ] مدیریت ساختار شرکت مادر، شعبه و انبارهای مجاز

## نکته مهم حسابداری
گزارش فعلی فقط سود ناخالص را بر اساس قیمت و بهای تمام‌شده ثبت‌شده در زمان فروش نشان می‌دهد. هزینه‌های جاری، بدهی تأمین‌کنندگان، مالیات و مرجوعی‌ها هنوز در محاسبات کامل وارد نشده‌اند؛ بنابراین این گزارش سود خالص یا دفتر حسابداری کامل نیست.

---

# English

## Milestone 1: Offline-first MVP
- [x] Shared .NET MAUI application targeting Android and Windows
- [x] SQLite models for products, sales, and sale lines
- [x] Product entry and lookup by name, SKU, barcode, and QR value
- [x] Grid/list density switch
- [x] One-item checkout with stock validation and invoice number
- [x] Daily, monthly, yearly gross sales/cost/profit summary
- [ ] Confirm automated Windows and Android builds and fix platform-specific issues
- [ ] Run the manual acceptance checklist on both platforms ([test guide](TESTING.md))
- [x] Basic duplicate SKU/barcode/QR validation
- [x] Persian and Arabic digit normalization for numeric inputs
- [x] GitHub Actions workflow for .NET 9 builds

## Milestone 2: Store workflows
- [ ] Multi-line invoices and invoice history/detail
- [ ] Purchase receipts and stock movements
- [ ] Returns, discounts, payment methods, and operating expenses
- [ ] Printable invoice/PDF
- [ ] Product editing and deletion safeguards
- [x] Basic duplicate-code validation in product entry
- [ ] Backup/restore and export

## Milestone 3: Barcode and QR
- [ ] USB/Bluetooth scanner input workflow
- [ ] Camera-based barcode/QR scanning on Android
- [ ] Generate QR codes for products without a code

## Milestone 4: Synchronization
- [ ] Device IDs, change journal, conflict handling, and idempotent sync
- [ ] Local network sync service
- [ ] Optional hosted API for remote sync
- [ ] Sync status and retry queue in Android

## Milestone 5: Zarr Ecosystem
- [x] Secure MAAL connection to the Zarr ecosystem API using a dedicated token
- [x] Read-only product catalog and one-warehouse inventory snapshot
- [x] Token in platform SecureStorage and snapshot in local SQLite
- [x] Connection and last-sync status in Settings
- [x] Auto-map products using unique exact SKU/barcode matches
- [x] Durable offline sales outbox with stable external IDs and idempotent cash/POS posting to Zarr
- [x] Create Zarr sales invoices, stock issues and accounting journals
- [x] Manual mapping controls for unmatched products in MAAL Settings
- [ ] Customer mapping for credit sales, returns and safe mapping reassignment
- [ ] Parent-company, branch and allowed-warehouse management

## Important accounting note
The current report shows gross profit based on captured cost and sale price. It does not yet include operating expenses, supplier balances, tax, or returns, so it must not be treated as net profit or a complete accounting ledger.