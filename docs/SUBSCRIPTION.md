# MAAL Subscription Gate

## Current policy

| Build configuration | Subscription duration | Expired behavior |
|---|---:|---|
| Debug | 5 minutes | Read-only |
| Release | 40 days | Read-only |

The timer starts on the first call to `SubscriptionService.GetStatusAsync()`. The start time and last observed time are stored in MAUI SecureStorage.

## Register the service

In `MauiProgram.cs`:

```csharp
using Maal.Services;

builder.Services.AddSingleton<SubscriptionService>();
```

Inject `SubscriptionService` into pages and data services through constructor injection.

## Check status when the app starts

Call `GetStatusAsync()` during startup and whenever the page containing write actions becomes active.

```csharp
var status = await _subscriptionService.GetStatusAsync();

SaveButton.IsEnabled = status.CanWrite;
AddProductButton.IsEnabled = status.CanWrite;
EditProductButton.IsEnabled = status.CanWrite;
DeleteProductButton.IsEnabled = status.CanWrite;

if (!status.CanWrite)
{
    await DisplayAlert("MAAL", status.GetMessage("fa"), "باشه");
}
```

Use `GetMessage("en")` when the selected language is English. The Persian expired message is:

> اشتراک منقضی شده است؛ لطفاً خریداری کنید.

## Enforce read-only mode in the data layer

Disabling buttons is not sufficient. Every write operation must be guarded at the service/repository layer as well. This includes:

- Product insert, update, and delete.
- Stock intake and stock adjustments.
- Sales invoice creation, editing, and deletion.
- Any operation that changes balances, prices, or stored business data.

Example:

```csharp
await _subscriptionService.ExecuteWriteAsync(
    ct => _database.SaveProductAsync(product, ct));
```

For an existing write method that cannot use the wrapper:

```csharp
await _subscriptionService.EnsureCanWriteAsync();
await _database.SaveProductAsync(product);
```

Catch `SubscriptionWriteBlockedException` in the UI and show its `Status.GetMessage(selectedLanguage)` text. Read/query methods must not call the write guard, so users can continue viewing existing data after expiry.

## Five-minute test

1. Run the app using the **Debug** configuration.
2. On the first launch, the five-minute timer starts.
3. Before five minutes, write operations should work.
4. After five minutes, refresh the subscription status or reopen the page.
5. The app should still display existing data, while every guarded write throws `SubscriptionWriteBlockedException` and the UI displays the expired message.

Debug builds always use the five-minute test period. Release builds always use forty days.

## Important implementation boundary

The repository currently has no MAUI project, application pages, database service, or `MauiProgram.cs`. This commit adds the subscription model, secure-storage service, and integration instructions. The service is not yet wired into actual screens or database writes because those application files do not exist in this repository yet.

This is an offline client-side trial gate, not a tamper-proof commercial licensing backend. SecureStorage and clock rollback detection make casual resets harder, but reinstalling/clearing app data or advanced device manipulation can bypass an offline-only trial. Before selling subscriptions, add server-issued signed licenses and periodic server validation.
