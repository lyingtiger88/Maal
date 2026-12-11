using System.Text.Json;
using Maal.Models;
using Microsoft.Maui.Storage;

namespace Maal.Services;

/// <summary>
/// Offline subscription gate for MAAL.
/// Debug builds use a five-minute test period; Release builds use forty days.
/// All data-changing operations must call EnsureCanWriteAsync or ExecuteWriteAsync.
/// </summary>
public sealed class SubscriptionService
{
    private const string StorageKey = "maal.subscription.state.v1";
    private static readonly TimeSpan ClockRollbackTolerance = TimeSpan.FromMinutes(2);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

#if DEBUG
    private static readonly TimeSpan SubscriptionDuration = TimeSpan.FromMinutes(5);
    public const bool IsTestMode = true;
#else
    private static readonly TimeSpan SubscriptionDuration = TimeSpan.FromDays(40);
    public const bool IsTestMode = false;
#endif

    private readonly ISecureStorage _secureStorage;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _mutex = new(1, 1);

    public SubscriptionService(
        ISecureStorage? secureStorage = null,
        TimeProvider? timeProvider = null)
    {
        _secureStorage = secureStorage ?? SecureStorage.Default;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>
    /// Starts the trial on first use and returns the current subscription state.
    /// Call this when the application starts and refresh it before showing write actions.
    /// </summary>
    public async Task<SubscriptionStatus> GetStatusAsync(
        CancellationToken cancellationToken = default)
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

                    if (record is null ||
                        record.StartedAtUtc == default ||
                        record.LastSeenUtc == default)
                    {
                        return CreateBlockedStatus(SubscriptionState.InvalidStoredState, null);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                // Fail closed: if the local secure store cannot be read or written,
                // never allow data-changing operations.
                return CreateBlockedStatus(SubscriptionState.StorageUnavailable, null);
            }

            if (record.IsBlocked)
            {
                return CreateBlockedStatus(
                    SubscriptionState.ClockTamperingDetected,
                    record.StartedAtUtc + SubscriptionDuration);
            }

            if (now < record.LastSeenUtc - ClockRollbackTolerance)
            {
                record.IsBlocked = true;

                try
                {
                    await SaveRecordAsync(record);
                }
                catch
                {
                    // The current session remains blocked even if the block flag
                    // cannot be persisted.
                }

                return CreateBlockedStatus(
                    SubscriptionState.ClockTamperingDetected,
                    record.StartedAtUtc + SubscriptionDuration);
            }

            // Avoid writing to secure storage on every status refresh.
            if (now - record.LastSeenUtc >= TimeSpan.FromMinutes(1))
            {
                record.LastSeenUtc = now;

                try
                {
                    await SaveRecordAsync(record);
                }
                catch
                {
                    return CreateBlockedStatus(
                        SubscriptionState.StorageUnavailable,
                        record.StartedAtUtc + SubscriptionDuration);
                }
            }

            var expiresAt = record.StartedAtUtc + SubscriptionDuration;
            var remaining = expiresAt - now;

            if (remaining <= TimeSpan.Zero)
            {
                return new SubscriptionStatus(
                    SubscriptionState.Expired,
                    IsTestMode,
                    expiresAt,
                    TimeSpan.Zero);
            }

            return new SubscriptionStatus(
                SubscriptionState.Active,
                IsTestMode,
                expiresAt,
                remaining);
        }
        finally
        {
            _mutex.Release();
        }
    }

    /// <summary>
    /// Throws before a database write if the subscription is not active.
    /// Use this inside every insert, update, delete, sale, and stock-adjustment path.
    /// </summary>
    public async Task EnsureCanWriteAsync(CancellationToken cancellationToken = default)
    {
        var status = await GetStatusAsync(cancellationToken);

        if (!status.CanWrite)
        {
            throw new SubscriptionWriteBlockedException(status);
        }
    }

    /// <summary>
    /// Runs a data-changing operation only while the subscription is active.
    /// Prefer this wrapper for all repository/database write operations.
    /// </summary>
    public async Task ExecuteWriteAsync(
        Func<CancellationToken, Task> writeOperation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(writeOperation);

        await EnsureCanWriteAsync(cancellationToken);
        await writeOperation(cancellationToken);
    }

    public async Task<T> ExecuteWriteAsync<T>(
        Func<CancellationToken, Task<T>> writeOperation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(writeOperation);

        await EnsureCanWriteAsync(cancellationToken);
        return await writeOperation(cancellationToken);
    }

    private Task SaveRecordAsync(SubscriptionRecord record)
    {
        var json = JsonSerializer.Serialize(record, JsonOptions);
        return _secureStorage.SetAsync(StorageKey, json);
    }

    private static SubscriptionStatus CreateBlockedStatus(
        SubscriptionState state,
        DateTimeOffset? expiresAtUtc)
    {
        return new SubscriptionStatus(
            state,
            IsTestMode,
            expiresAtUtc,
            TimeSpan.Zero);
    }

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
