# نقشه راه توسعه | Development Roadmap

## مرحله ۱: نسخه اولیه آفلاین (MVP)
- [x] ساختار مشترک .NET MAUI برای ویندوز و اندروید
- [x] مدل‌های SQLite برای کالاها، فاکتورها و اقلام فروش
- [x] ثبت و جستجوی کالا با نام، کد داخلی، بارکد و مقدار QR
- [x] تغییر نمایش کالاها بین حالت ماتریسی و لیستی
- [x] فروش تک‌قلمی با کنترل موجودی و تولید شماره فاکتور
- [x] گزارش اولیه فروش، بهای تمام‌شده و سود ناخالص روزانه، ماهانه و سالانه
- [ ] ساخت و اجرای واقعی روی ویندوز و اندروید و رفع خطاهای احتمالی
- [ ] افزودن آزمون برای موجودی، قیمت‌گذاری و گزارش‌ها

## مرحله ۲: گردش‌کار فروشگاه
- [ ] فاکتور چندقلمی و تاریخچه/جزئیات فاکتورها
- [ ] ثبت فاکتور خرید و گردش ورود و خروج کالا
- [ ] مرجوعی، تخفیف، روش‌های پرداخت و هزینه‌های جاری
- [ ] چاپ فاکتور و خروجی PDF
- [ ] ویرایش کالا، محافظت از حذف ناخواسته و جلوگیری از کدهای تکراری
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
- [ ] Build and run on Windows and Android; fix platform-specific issues
- [ ] Add tests for stock, pricing, and reporting

## Milestone 2: Store workflows
- [ ] Multi-line invoices and invoice history/detail
- [ ] Purchase receipts and stock movements
- [ ] Returns, discounts, payment methods, and operating expenses
- [ ] Printable invoice/PDF
- [ ] Product editing, deletion safeguards, and duplicate-code validation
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

## Important accounting note
The current report shows gross profit based on captured cost and sale price. It does not yet include operating expenses, supplier balances, tax, or returns, so it must not be treated as net profit or a complete accounting ledger.