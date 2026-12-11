using AdvancedShoppingApp.Models;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Maui.Storage;

namespace AdvancedShoppingApp.Services;

public sealed class ZarrIntegrationService
{
    private const string ApiUrlKey = "integration.zarr.apiBaseUrl";
    private const string TokenKey = "maal.zarr.integrationToken";
    private const string LastSyncKey = "integration.zarr.lastSyncUtc";
    private const string WarehouseNameKey = "integration.zarr.warehouseName";

    private readonly StoreDatabase _database;
    private readonly HttpClient _httpClient = new();
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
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

        if (!string.IsNullOrWhiteSpace(token))
        {
            var cleanToken = token.Trim();
            if (!cleanToken.StartsWith("zarr_int_", StringComparison.Ordinal))
                throw new InvalidOperationException("کلید اتصال زر معتبر نیست.");

            await SecureStorage.Default.SetAsync(TokenKey, cleanToken);
        }
        else if (!await HasSavedTokenAsync())
        {
            throw new InvalidOperationException("کلید محرمانه اتصال زر را وارد کنید.");
        }

        await _database.SetSettingAsync(ApiUrlKey, normalizedUrl);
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
        await _database.SetSettingAsync(LastSyncKey, syncedAt.ToString("O"));
        await _database.SetSettingAsync(WarehouseNameKey, snapshot.WarehouseName ?? string.Empty);

        return new ZarrSyncResult(
            localSnapshot.Count,
            localSnapshot.Count(x => x.WarehouseQuantity > 0),
            snapshot.WarehouseName ?? "بدون انبار متصل",
            syncedAt);
    }

    public async Task DisconnectAsync()
    {
        SecureStorage.Default.Remove(TokenKey);
        await _database.SetSettingAsync(ApiUrlKey, string.Empty);
        await _database.SetSettingAsync(LastSyncKey, string.Empty);
        await _database.SetSettingAsync(WarehouseNameKey, string.Empty);
        await _database.ClearZarrSnapshotAsync();
    }

    private sealed class ZarrMaalSnapshotDto
    {
        public Guid CompanyId { get; set; }
        public Guid? WarehouseId { get; set; }
        public string? WarehouseName { get; set; }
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
    DateTime SyncedAtUtc);
