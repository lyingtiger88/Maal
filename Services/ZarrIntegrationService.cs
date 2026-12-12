using AdvancedShoppingApp.Models;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Maui.Storage;

namespace AdvancedShoppingApp.Services;

public sealed class ZarrIntegrationService
{
    private const string ApiUrlKey = "integration.zarr.apiBaseUrl";
    private const string TokenKey = "maal.zarr.integrationToken";
    private const string LastSyncKey = "integration.zarr.lastSyncUtc";
    private const string WarehouseNameKey = "integration.zarr.warehouseName";
    private const string IntegrationEnabledKey = "integration.zarr.enabled";
    private const string SalesWriteEnabledKey = "integration.zarr.salesWriteEnabled";
    private const string BaseCurrencyCodeKey = "integration.zarr.baseCurrencyCode";
    private const string BaseCurrencyNameKey = "integration.zarr.baseCurrencyName";
    private const string BaseCurrencySymbolKey = "integration.zarr.baseCurrencySymbol";
    private const string LastCompanyIdKey = "integration.zarr.companyId";
    private const string LastWarehouseIdKey = "integration.zarr.warehouseId";

    private static readonly SemaphoreSlim SalesSyncGate = new(1, 1);
    private readonly StoreDatabase _database;
    private readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromSeconds(60) };
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public ZarrIntegrationService(StoreDatabase database)
    {
        _database = database;
    }

    public Task<string?> GetApiBaseUrlAsync()
        => _database.GetSettingAsync(ApiUrlKey);

    public Task<string?> GetLastSyncAsync()
        => _database.GetSettingAsync(LastSyncKey);

    public Task<string?> GetWarehouseNameAsync()
        => _database.GetSettingAsync(WarehouseNameKey);

    public Task<string?> GetBaseCurrencyCodeAsync()
        => _database.GetSettingAsync(BaseCurrencyCodeKey);

    public Task<string?> GetBaseCurrencyNameAsync()
        => _database.GetSettingAsync(BaseCurrencyNameKey);

    public async Task<bool> GetSalesWriteEnabledAsync()
        => string.Equals(
            await _database.GetSettingAsync(SalesWriteEnabledKey),
            "true",
            StringComparison.OrdinalIgnoreCase);

    public async Task<bool> HasSavedTokenAsync()
        => !string.IsNullOrWhiteSpace(await SecureStorage.Default.GetAsync(TokenKey));

    public async Task<bool> HasConnectionAsync()
    {
        var apiBaseUrl = await _database.GetSettingAsync(ApiUrlKey);
        return !string.IsNullOrWhiteSpace(apiBaseUrl) &&
               await HasSavedTokenAsync();
    }

    public async Task SaveConnectionAsync(string apiBaseUrl, string? token)
    {
        var normalizedUrl = apiBaseUrl.Trim().TrimEnd('/');
        if (!Uri.TryCreate(normalizedUrl, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException(
                "برای اتصال بین دستگاه‌ها، نشانی HTTPS معتبر سرور زر لازم است.");
        }

        var existingToken = await SecureStorage.Default.GetAsync(TokenKey);
        var effectiveToken = existingToken;

        if (!string.IsNullOrWhiteSpace(token))
        {
            effectiveToken = token.Trim();
            if (!effectiveToken.StartsWith("zarr_int_", StringComparison.Ordinal))
                throw new InvalidOperationException("کلید اتصال زر معتبر نیست.");

            await SecureStorage.Default.SetAsync(TokenKey, effectiveToken);
        }
        else if (string.IsNullOrWhiteSpace(existingToken))
        {
            throw new InvalidOperationException("کلید محرمانه اتصال زر را وارد کنید.");
        }

        var existingApiUrl = await _database.GetSettingAsync(ApiUrlKey);
        var sameConnection = string.Equals(
                existingApiUrl?.Trim().TrimEnd('/'),
                normalizedUrl,
                StringComparison.OrdinalIgnoreCase) &&
            string.Equals(existingToken, effectiveToken, StringComparison.Ordinal);

        await _database.SetSettingAsync(ApiUrlKey, normalizedUrl);
        if (sameConnection)
        {
            await _database.SetSettingAsync(IntegrationEnabledKey, "true");
            return;
        }

        // A changed token or API host may point at a different company or warehouse.
        // Invalidate the previous snapshot before allowing any sale write-back.
        await _database.SetSettingAsync(LastSyncKey, string.Empty);
        await _database.SetSettingAsync(WarehouseNameKey, string.Empty);
        await _database.SetSettingAsync(BaseCurrencyCodeKey, string.Empty);
        await _database.SetSettingAsync(BaseCurrencyNameKey, string.Empty);
        await _database.SetSettingAsync(BaseCurrencySymbolKey, string.Empty);
        await _database.SetSettingAsync(LastCompanyIdKey, string.Empty);
        await _database.SetSettingAsync(LastWarehouseIdKey, string.Empty);
        await _database.SetSettingAsync(SalesWriteEnabledKey, "false");
        await _database.ClearZarrSnapshotAsync();
        await _database.ClearZarrProductMappingsAsync();
        await _database.SetSettingAsync(IntegrationEnabledKey, "true");
    }

    public async Task TrySyncPendingSalesOnlyAsync()
    {
        try
        {
            var apiBaseUrl = (await _database.GetSettingAsync(ApiUrlKey))
                ?.Trim()
                .TrimEnd('/');
            var token = await SecureStorage.Default.GetAsync(TokenKey);
            if (string.IsNullOrWhiteSpace(apiBaseUrl) ||
                string.IsNullOrWhiteSpace(token) ||
                !await GetSalesWriteEnabledAsync())
                return;

            var currencyCode = await _database.GetSettingAsync(BaseCurrencyCodeKey) ?? string.Empty;
            var currencyName = await _database.GetSettingAsync(BaseCurrencyNameKey) ?? string.Empty;
            var currencySymbol = await _database.GetSettingAsync(BaseCurrencySymbolKey);
            var companyId = await _database.GetSettingAsync(LastCompanyIdKey) ?? string.Empty;
            var warehouseId = await _database.GetSettingAsync(LastWarehouseIdKey) ?? string.Empty;
            await SyncPendingSalesAsync(
                apiBaseUrl,
                token,
                companyId,
                warehouseId,
                currencyCode,
                currencyName,
                currencySymbol);
        }
        catch
        {
            // The local sale is already committed. Background synchronization
            // will retry without interrupting checkout or receipt printing.
        }
    }

    public async Task<ZarrSyncResult> SyncAsync()
    {
        var apiBaseUrl = (await _database.GetSettingAsync(ApiUrlKey))
            ?.Trim()
            .TrimEnd('/');
        var token = await SecureStorage.Default.GetAsync(TokenKey);

        if (string.IsNullOrWhiteSpace(apiBaseUrl) ||
            string.IsNullOrWhiteSpace(token))
        {
            throw new InvalidOperationException("ابتدا اتصال زر را در تنظیمات ذخیره کنید.");
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            apiBaseUrl + "/api/ecosystem/v1/maal/snapshot");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var response = await _httpClient.SendAsync(request);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            throw new InvalidOperationException(
                "دسترسی اتصال مال در زر معتبر نیست یا مجوز کاتالوگ/موجودی لغو شده است.");
        }
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        var snapshot = JsonSerializer.Deserialize<ZarrMaalSnapshotDto>(json, JsonOptions)
            ?? throw new InvalidDataException("پاسخ کاتالوگ زر قابل خواندن نیست.");

        var inventoryByProduct = (snapshot.Inventory ?? [])
            .GroupBy(x => x.ProductId)
            .ToDictionary(x => x.Key, x => x.First());
        var syncedAt = DateTime.UtcNow;
        await _database.SetSettingAsync(
            SalesWriteEnabledKey,
            snapshot.SalesWriteEnabled ? "true" : "false");
        var previousCompanyId = await _database.GetSettingAsync(LastCompanyIdKey);
        var previousWarehouseId = await _database.GetSettingAsync(LastWarehouseIdKey);
        if ((!string.IsNullOrWhiteSpace(previousCompanyId) &&
             !string.Equals(previousCompanyId, snapshot.CompanyId.ToString(), StringComparison.OrdinalIgnoreCase)) ||
            (!string.IsNullOrWhiteSpace(previousWarehouseId) &&
             !string.Equals(previousWarehouseId, snapshot.WarehouseId?.ToString() ?? string.Empty, StringComparison.OrdinalIgnoreCase)))
        {
            await _database.ClearZarrProductMappingsAsync();
        }

        var localSnapshot = (snapshot.Products ?? [])
            .Select(product =>
            {
                inventoryByProduct.TryGetValue(product.Id, out var stock);
                return new ZarrProductSnapshot
                {
                    ExternalProductId = product.Id.ToString(),
                    Sku = product.Sku ?? string.Empty,
                    Name = product.Name ?? string.Empty,
                    Barcode = product.Barcode ?? string.Empty,
                    UnitName = product.UnitName ?? string.Empty,
                    SalesPrice = product.SalesPrice,
                    DefaultPurchasePrice = product.DefaultPurchasePrice,
                    WarehouseQuantity = stock?.Quantity ?? 0m,
                    MinimumStock = product.MinimumStock,
                    IsLowStock = stock?.IsLowStock ?? false,
                    IsActive = product.IsActive,
                    CompanyId = snapshot.CompanyId.ToString(),
                    WarehouseId = snapshot.WarehouseId?.ToString() ?? string.Empty,
                    WarehouseName = snapshot.WarehouseName ?? string.Empty,
                    SyncedAtUtc = syncedAt
                };
            })
            .ToList();

        await _database.ReplaceZarrSnapshotAsync(localSnapshot);
        var autoMappedCount = await _database.AutoMapZarrProductsAsync(localSnapshot);
        await _database.SetSettingAsync(LastSyncKey, syncedAt.ToString("O"));
        await _database.SetSettingAsync(WarehouseNameKey, snapshot.WarehouseName ?? string.Empty);
        await _database.SetSettingAsync(BaseCurrencyCodeKey, snapshot.BaseCurrencyCode ?? string.Empty);
        await _database.SetSettingAsync(BaseCurrencyNameKey, snapshot.BaseCurrencyName ?? string.Empty);
        await _database.SetSettingAsync(BaseCurrencySymbolKey, snapshot.BaseCurrencySymbol ?? string.Empty);
        await _database.SetSettingAsync(LastCompanyIdKey, snapshot.CompanyId.ToString());
        await _database.SetSettingAsync(LastWarehouseIdKey, snapshot.WarehouseId?.ToString() ?? string.Empty);

        var salesSync = await SyncPendingSalesAsync(
            apiBaseUrl,
            token,
            snapshot.CompanyId.ToString(),
            snapshot.WarehouseId?.ToString() ?? string.Empty,
            snapshot.BaseCurrencyCode ?? string.Empty,
            snapshot.BaseCurrencyName ?? string.Empty,
            snapshot.BaseCurrencySymbol ?? string.Empty);

        return new ZarrSyncResult(
            localSnapshot.Count,
            localSnapshot.Count(x => x.WarehouseQuantity > 0),
            snapshot.WarehouseName ?? "بدون انبار متصل",
            syncedAt,
            autoMappedCount,
            salesSync.SyncedCount,
            salesSync.PendingCount,
            salesSync.NeedsAttentionCount,
            snapshot.BaseCurrencyName ?? snapshot.BaseCurrencyCode ?? string.Empty);
    }

    public async Task DisconnectAsync()
    {
        SecureStorage.Default.Remove(TokenKey);
        await _database.SetSettingAsync(IntegrationEnabledKey, "false");
        await _database.SetSettingAsync(ApiUrlKey, string.Empty);
        await _database.SetSettingAsync(LastSyncKey, string.Empty);
        await _database.SetSettingAsync(WarehouseNameKey, string.Empty);
        await _database.SetSettingAsync(BaseCurrencyCodeKey, string.Empty);
        await _database.SetSettingAsync(BaseCurrencyNameKey, string.Empty);
        await _database.SetSettingAsync(BaseCurrencySymbolKey, string.Empty);
        await _database.SetSettingAsync(LastCompanyIdKey, string.Empty);
        await _database.SetSettingAsync(LastWarehouseIdKey, string.Empty);
        await _database.SetSettingAsync(SalesWriteEnabledKey, "false");
        await _database.ClearZarrSnapshotAsync();
        await _database.ClearZarrProductMappingsAsync();
    }

    private async Task<ZarrSalesSyncResult> SyncPendingSalesAsync(
        string apiBaseUrl,
        string token,
        string companyId,
        string warehouseId,
        string baseCurrencyCode,
        string baseCurrencyName,
        string? baseCurrencySymbol)
    {
        await SalesSyncGate.WaitAsync();
        try
        {
            return await SyncPendingSalesCoreAsync(
                apiBaseUrl,
                token,
                companyId,
                warehouseId,
                baseCurrencyCode,
                baseCurrencyName,
                baseCurrencySymbol);
        }
        finally
        {
            SalesSyncGate.Release();
        }
    }

    private async Task<ZarrSalesSyncResult> SyncPendingSalesCoreAsync(
        string apiBaseUrl,
        string token,
        string companyId,
        string warehouseId,
        string baseCurrencyCode,
        string baseCurrencyName,
        string? baseCurrencySymbol)
    {
        var pending = await _database.GetPendingZarrSalesAsync();
        if (pending.Count == 0)
            return new ZarrSalesSyncResult(0, 0, 0);

        if (!await GetSalesWriteEnabledAsync())
        {
            foreach (var outbox in pending)
            {
                await _database.UpdateZarrSaleOutboxAsync(
                    outbox.SaleId,
                    "NeedsAttention",
                    "اتصال زر مجوز sales.write ندارد؛ فروش محلی حفظ شده اما به زر ارسال نمی‌شود.");
            }

            return new ZarrSalesSyncResult(0, 0, pending.Count);
        }

        var mappings = await _database.GetZarrProductMappingsAsync();
        var mappingByLocalProduct = mappings.ToDictionary(x => x.LocalProductId);
        var storeCurrency = await _database.GetSettingAsync("ui.currency") ?? string.Empty;
        var currencyLabels = new[] { baseCurrencyCode, baseCurrencyName, baseCurrencySymbol };
        var currencyMatches = currencyLabels.Any(x =>
            !string.IsNullOrWhiteSpace(x) &&
            NormalizeCurrency(x) == NormalizeCurrency(storeCurrency));

        var syncedCount = 0;
        var pendingCount = 0;
        var needsAttentionCount = 0;

        foreach (var outbox in pending)
        {
            if (string.IsNullOrWhiteSpace(warehouseId))
            {
                await _database.UpdateZarrSaleOutboxAsync(
                    outbox.SaleId,
                    "NeedsAttention",
                    "اتصال مال به انبار مشخصی متصل نیست؛ فروش به زر ارسال نشد.");
                needsAttentionCount++;
                continue;
            }

            if (string.IsNullOrWhiteSpace(outbox.CompanyId) ||
                string.IsNullOrWhiteSpace(outbox.WarehouseId))
            {
                await _database.SetZarrSaleOutboxScopeAsync(
                    outbox.SaleId,
                    companyId,
                    warehouseId);
            }
            else if (!string.Equals(outbox.CompanyId, companyId, StringComparison.OrdinalIgnoreCase) ||
                     !string.Equals(outbox.WarehouseId, warehouseId, StringComparison.OrdinalIgnoreCase))
            {
                await _database.UpdateZarrSaleOutboxAsync(
                    outbox.SaleId,
                    "NeedsAttention",
                    "شرکت یا انبار اتصال زر نسبت به زمان ثبت فروش تغییر کرده است؛ برای جلوگیری از ارسال به انبار اشتباه، این فروش متوقف شد.");
                needsAttentionCount++;
                continue;
            }

            var sale = await _database.GetSaleAsync(outbox.SaleId);
            if (sale is null)
            {
                await _database.UpdateZarrSaleOutboxAsync(
                    outbox.SaleId, "NeedsAttention", "فاکتور محلی متناظر با ردیف صف پیدا نشد.");
                needsAttentionCount++;
                continue;
            }

            if (sale.PaymentMethod == "Credit")
            {
                await _database.UpdateZarrSaleOutboxAsync(
                    sale.Id,
                    "NeedsAttention",
                    "فروش نسیه تا زمان نگاشت مشتری و حساب تفصیلی در زر ارسال نمی‌شود.");
                needsAttentionCount++;
                continue;
            }

            if (!currencyMatches)
            {
                await _database.UpdateZarrSaleOutboxAsync(
                    sale.Id,
                    "NeedsAttention",
                    $"واحد پول مال ({storeCurrency}) با ارز پایه زر ({baseCurrencyName} / {baseCurrencyCode}) تطبیق ندارد.");
                needsAttentionCount++;
                continue;
            }

            var saleItems = await _database.GetSaleItemsAsync(sale.Id);
            var missingMappings = saleItems
                .Where(x => !mappingByLocalProduct.ContainsKey(x.ProductId))
                .Select(x => x.ProductName)
                .Distinct()
                .ToArray();

            if (missingMappings.Length > 0)
            {
                await _database.UpdateZarrSaleOutboxAsync(
                    sale.Id,
                    "NeedsAttention",
                    "برای این کالاها تطبیق یکتای SKU یا بارکد با زر پیدا نشد: " +
                    string.Join("، ", missingMappings));
                needsAttentionCount++;
                continue;
            }

            var netLines = saleItems
                .Select(x => Math.Max(0m, x.UnitPriceAtSale * x.Quantity - x.LineDiscount))
                .ToArray();
            var totalNet = netLines.Sum();
            if (Math.Abs(totalNet - (sale.TotalAmount - sale.TaxAmount)) > 1m)
            {
                await _database.UpdateZarrSaleOutboxAsync(
                    sale.Id,
                    "NeedsAttention",
                    "جمع ردیف‌های فاکتور با مبلغ خالص فروش برابر نیست؛ ارسال برای جلوگیری از مغایرت متوقف شد.");
                needsAttentionCount++;
                continue;
            }

            var remainingTax = sale.TaxAmount;
            var lines = new List<ZarrMaalSaleLineDto>(saleItems.Count);
            for (var index = 0; index < saleItems.Count; index++)
            {
                var item = saleItems[index];
                var tax = index == saleItems.Count - 1
                    ? remainingTax
                    : totalNet <= 0m
                        ? 0m
                        : decimal.Round(
                            sale.TaxAmount * netLines[index] / totalNet,
                            0,
                            MidpointRounding.AwayFromZero);
                tax = Math.Clamp(tax, 0m, Math.Max(0m, remainingTax));
                remainingTax -= tax;

                lines.Add(new ZarrMaalSaleLineDto(
                    Guid.Parse(mappingByLocalProduct[item.ProductId].ExternalProductId),
                    item.Quantity,
                    item.UnitPriceAtSale,
                    item.LineDiscount,
                    tax));
            }

            var payload = new ZarrMaalSaleRequestDto(
                outbox.ExternalSaleId,
                sale.InvoiceNumber,
                DateOnly.FromDateTime(sale.SoldAtUtc.ToLocalTime()),
                sale.PaymentMethod,
                baseCurrencyCode,
                lines);

            try
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Post,
                    apiBaseUrl + "/api/ecosystem/v1/maal/sales")
                {
                    Content = JsonContent.Create(payload, options: JsonOptions)
                };
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                using var response = await _httpClient.SendAsync(request);
                var responseBody = await response.Content.ReadAsStringAsync();

                if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                {
                    await _database.UpdateZarrSaleOutboxAsync(
                        sale.Id,
                        "NeedsAttention",
                        "توکن زر مجوز sales.write ندارد یا اتصال لغو شده است.");
                    needsAttentionCount++;
                    break;
                }

                if (!response.IsSuccessStatusCode)
                {
                    var error = TryReadApiError(responseBody) ??
                        $"ارسال فروش به زر ناموفق بود (HTTP {(int)response.StatusCode}).";
                    await _database.UpdateZarrSaleOutboxAsync(
                        sale.Id,
                        "NeedsAttention",
                        error);
                    needsAttentionCount++;
                    continue;
                }

                var result = JsonSerializer.Deserialize<ZarrMaalSaleResultDto>(
                    responseBody,
                    JsonOptions) ?? throw new InvalidDataException("پاسخ ثبت فروش زر قابل خواندن نیست.");

                await _database.UpdateZarrSaleOutboxAsync(
                    sale.Id,
                    "Synced",
                    null,
                    result.InvoiceId.ToString(),
                    result.InvoiceNumber);
                syncedCount++;
            }
            catch (Exception ex)
            {
                await _database.UpdateZarrSaleOutboxAsync(
                    sale.Id,
                    "Pending",
                    "خطای موقت در ارسال فروش: " + ex.Message);
                pendingCount++;
            }
        }

        return new ZarrSalesSyncResult(
            syncedCount,
            pendingCount,
            needsAttentionCount);
    }

    private static string NormalizeCurrency(string value)
        => value.Trim()
            .Replace("ي", "ی", StringComparison.Ordinal)
            .Replace("ك", "ک", StringComparison.Ordinal)
            .ToUpperInvariant();

    private static string? TryReadApiError(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.TryGetProperty("error", out var error))
                return error.GetString();
        }
        catch
        {
            // The server may return a plain-text proxy or hosting error.
        }

        return string.IsNullOrWhiteSpace(json) ? null : json;
    }

    private sealed record ZarrMaalSaleRequestDto(
        string ExternalSaleId,
        string InvoiceNumber,
        DateOnly DocumentDate,
        string PaymentMethod,
        string CurrencyCode,
        IReadOnlyList<ZarrMaalSaleLineDto> Lines);

    private sealed record ZarrMaalSaleLineDto(
        Guid ProductId,
        decimal Quantity,
        decimal UnitPrice,
        decimal DiscountAmount,
        decimal TaxAmount);

    private sealed class ZarrMaalSaleResultDto
    {
        public Guid InvoiceId { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public Guid? JournalEntryId { get; set; }
        public string? JournalNumber { get; set; }
        public decimal GrandTotal { get; set; }
        public bool AlreadyProcessed { get; set; }
        public DateTimeOffset? PostedAt { get; set; }
    }

    private sealed record ZarrSalesSyncResult(
        int SyncedCount,
        int PendingCount,
        int NeedsAttentionCount);

    private sealed class ZarrMaalSnapshotDto
    {
        public Guid CompanyId { get; set; }
        public Guid? WarehouseId { get; set; }
        public string? WarehouseName { get; set; }
        public string? BaseCurrencyCode { get; set; }
        public string? BaseCurrencyName { get; set; }
        public string? BaseCurrencySymbol { get; set; }
        public bool SalesWriteEnabled { get; set; }
        public List<ZarrMaalProductDto>? Products { get; set; }
        public List<ZarrMaalInventoryDto>? Inventory { get; set; }
        public DateTimeOffset GeneratedAtUtc { get; set; }
    }

    private sealed class ZarrMaalProductDto
    {
        public Guid Id { get; set; }
        public string? Sku { get; set; }
        public string? Name { get; set; }
        public string? Barcode { get; set; }
        public string? UnitName { get; set; }
        public decimal SalesPrice { get; set; }
        public decimal? DefaultPurchasePrice { get; set; }
        public bool IsActive { get; set; }
        public decimal MinimumStock { get; set; }
    }

    private sealed class ZarrMaalInventoryDto
    {
        public Guid ProductId { get; set; }
        public decimal Quantity { get; set; }
        public bool IsLowStock { get; set; }
    }
}

public sealed record ZarrSyncResult(
    int ProductCount,
    int InStockProductCount,
    string WarehouseName,
    DateTime SyncedAtUtc,
    int AutoMappedProductCount,
    int SyncedSalesCount,
    int PendingSalesCount,
    int NeedsAttentionSalesCount,
    string BaseCurrencyName);
