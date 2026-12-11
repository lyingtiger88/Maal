using System.Text.Json;
using AdvancedShoppingApp.Models;
using Microsoft.Maui.Storage;

namespace AdvancedShoppingApp.Services;

/// <summary>
/// Offline trial/subscription gate.
/// Debug builds are limited to five minutes for testing; Release builds use forty days.
/// All user-data mutations must call EnsureCanWriteAsync before writing.
/// </summary>
public sealed class SubscriptionService
{
    private static readonly TimeSpan ClockRollbackTolerance = TimeSpan.FromMinutes(2);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

#if DEBUG
    private const string StorageKey = "maal.subscription.debug.v1";
    private static readonly TimeSpan SubscriptionDuration = TimeSpan.FromMinutes(5);
    public const bool IsTestMode = true;
#else
    private const string StorageKey = "maal.subscription.release.v1";
    private static readonly TimeSpan SubscriptionDuration = TimeSpan.FromDays(40);
    public const bool IsTestMode = false;
#endif

    private readonly ISecureStorage _secureStorage;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _mutex = new(1, 1);

    public SubscriptionService(ISecureStorage? secureStorage = null, TimeProvider? timeProvider = null)
    {
        _secureStorage = secureStorage ?? SecureStorage.Default;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<SubscriptionStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        await _mutex.WaitAsync(cancellationToken);
        try
        {
            var now = _timeProvider.GetUtcNow();
            SubscriptionRecord record;

            try
            {
                var json = await _secureStorage.GetAsync(StorageKey);
                if (string.IsNullOrWhiteSpace(json))
                {
                    record = new SubscriptionRecord
                    {
                        StartedAtUtc = now,
                        LastSeenUtc = now
                    };
                    await SaveRecordAsync(record);
                }
                else
                {
                    record = JsonSerializer.Deserialize<SubscriptionRecord>(json, JsonOptions)!;
                    if (record is null || record.StartedAtUtc == default || record.LastSeenUtc == default)
                        return Blocked(SubscriptionState.InvalidStoredState, null);
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                // Fail closed: no write access if secure storage is unavailable.
                return Blocked(SubscriptionState.StorageUnavailable, null);
            }

            var expiry = record.StartedAtUtc + SubscriptionDuration;

            if (record.IsBlocked)
                return Blocked(SubscriptionState.ClockTamperingDetected, expiry);

            if (now < record.LastSeenUtc - ClockRollbackTolerance)
            {
                record.IsBlocked = true;
                try { await SaveRecordAsync(record); } catch { /* remain blocked for this session */ }
                return Blocked(SubscriptionState.ClockTamperingDetected, expiry);
            }

            // Persist the last-seen timestamp periodically, not on every UI refresh.
            if (now - record.LastSeenUtc >= TimeSpan.FromMinutes(1))
            {
                record.LastSeenUtc = now;
                try
                {
                    await SaveRecordAsync(record);
                }
                catch
                {
                    return Blocked(SubscriptionState.StorageUnavailable, expiry);
                }
            }

            var remaining = expiry - now;
            if (remaining <= TimeSpan.Zero)
                return new SubscriptionStatus(SubscriptionState.Expired, IsTestMode, expiry, TimeSpan.Zero);

            return new SubscriptionStatus(SubscriptionState.Active, IsTestMode, expiry, remaining);
        }
        finally
        {
            _mutex.Release();
        }
    }

    public async Task EnsureCanWriteAsync(CancellationToken cancellationToken = default)
    {
        var status = await GetStatusAsync(cancellationToken);
        if (!status.CanWrite)
            throw new SubscriptionWriteBlockedException(status);
    }

    private Task SaveRecordAsync(SubscriptionRecord record)
    {
        var json = JsonSerializer.Serialize(record, JsonOptions);
        return _secureStorage.SetAsync(StorageKey, json);
    }

    private static SubscriptionStatus Blocked(SubscriptionState state, DateTimeOffset? expiry) =>
        new(state, IsTestMode, expiry, TimeSpan.Zero);

    private sealed class SubscriptionRecord
    {
        public SubscriptionRecord() { }

        public DateTimeOffset StartedAtUtc { get; set; }
        public DateTimeOffset LastSeenUtc { get; set; }
        public bool IsBlocked { get; set; }
    }
}

public sealed class SubscriptionWriteBlockedException : InvalidOperationException
{
    public SubscriptionStatus Status { get; }

    public SubscriptionWriteBlockedException(SubscriptionStatus status)
        : base(status.GetMessage("fa"))
    {
        Status = status;
    }
}
