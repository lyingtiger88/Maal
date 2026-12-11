# MAAL subscription and read-only mode

## Policy

| Configuration | Trial duration | After expiry |
|---|---:|---|
| Debug | 5 minutes | Read-only |
| Release | 40 days | Read-only |

The timer begins on the first application launch when `SubscriptionService.GetStatusAsync()` is called. Debug and Release use separate SecureStorage keys, so a Debug test does not consume the Release trial.

## What remains available after expiry

- Reading and searching existing products, customers, invoices, and reports.
- Viewing existing inventory and saved records.
- Creating a local backup of existing data.

## What is blocked after expiry

All data-changing methods in `StoreDatabase` check the subscription before writing, including:

- Product creation and editing.
- Sales and invoice registration.
- Stock movements and inventory changes.
- Customer records and ledger entries.
- Expense and reminder registration/completion.
- Settings and account creation.
- Restoring a backup.

At startup, MAAL displays the subscription status. While the app remains open, it checks the status periodically and displays the expiry message when the timer runs out. Database-level checks remain authoritative even if a screen button is still visible.

Persian expiry message:

> اشتراک منقضی شده است؛ لطفاً خریداری کنید.

English expiry message:

> Your subscription has expired. Please purchase a subscription.

## Testing the five-minute mode

1. Build and run the app with the **Debug** configuration.
2. On the first launch, the five-minute test timer begins.
3. Register a product and confirm it is visible.
4. Keep MAAL open until the test period expires.
5. Confirm the expiry message appears.
6. Confirm the product is still visible and new writes, edits, sales, stock changes, and restore operations are rejected.

To repeat a fresh test on the same Windows installation, clear the app's local secure-storage data or use a clean test profile. The Debug and Release trial keys are separate.

## Production licensing note

This implementation is an offline client-side trial gate. It stores trial timestamps in platform SecureStorage and detects significant clock rollback. It is suitable for initial functional testing, but it cannot fully prevent bypass through uninstall/reinstall, clearing application data, or advanced device manipulation.

Before commercial distribution, use server-issued signed licenses, customer/device activation, and periodic server validation. Do not treat this local-only trial as tamper-proof licensing.
