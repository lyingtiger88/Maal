# Roadmap

## Milestone 1: Offline-first MVP
- [x] Shared .NET MAUI application targeting Android and Windows
- [x] SQLite data layer for products, sales, and sale lines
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