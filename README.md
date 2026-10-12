# AdvancedShoppingApp

Offline-first retail inventory and point-of-sale application for Windows and Android.

## Planned MVP
- Product catalog with grid/list presentation and name/SKU/barcode/QR lookup
- Stock-in and stock adjustments
- Sales invoices with captured cost and selling price per line
- Daily, monthly, and yearly sales/profit reports
- Local-first storage and a synchronization-ready data model

## Initial implementation
The first milestone establishes the shared .NET MAUI app, SQLite persistence, product management, checkout, and reporting. Barcode camera scanning and multi-device synchronization will be added after the core workflows are tested.

## Requirements
- .NET 8 SDK (or the SDK version required by the installed MAUI workload)
- .NET MAUI workload for Android and Windows

See `docs/ROADMAP.md` for the implementation plan.