using Maal.Models;
using Maal.Services;
using Microsoft.Maui.Storage;
using SQLite;

namespace Maal.Data;

/// <summary>
/// Local-first SQLite product storage.
/// Every user-data write is protected by the subscription gate.
/// Read operations remain available after subscription expiry.
/// </summary>
public sealed class ProductDatabase
{
    private readonly SQLiteAsyncConnection _database;
    private readonly SubscriptionService _subscriptionService;
    private readonly Lazy<Task> _initialization;

    public ProductDatabase(SubscriptionService subscriptionService)
    {
        _subscriptionService = subscriptionService;

        var databasePath = Path.Combine(FileSystem.AppDataDirectory, "maal.db3");
        _database = new SQLiteAsyncConnection(
            databasePath,
            SQLiteOpenFlags.ReadWrite |
            SQLiteOpenFlags.Create |
            SQLiteOpenFlags.SharedCache);

        _initialization = new Lazy<Task>(InitializeCoreAsync);
    }

    private async Task InitializeCoreAsync()
    {
        await _database.CreateTableAsync<Product>();
    }

    private Task EnsureInitializedAsync() => _initialization.Value;

    public async Task<IReadOnlyList<Product>> GetProductsAsync()
    {
        await EnsureInitializedAsync();

        var products = await _database
            .Table<Product>()
            .OrderBy(product => product.Name)
            .ToListAsync();

        return products;
    }

    public async Task AddProductAsync(Product product, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(product);

        await _subscriptionService.ExecuteWriteAsync(async _ =>
        {
            await EnsureInitializedAsync();
            product.CreatedAtUtc = DateTime.UtcNow;
            product.UpdatedAtUtc = DateTime.UtcNow;
            await _database.InsertAsync(product);
        }, cancellationToken);
    }

    public async Task DeleteProductAsync(Product product, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(product);

        await _subscriptionService.ExecuteWriteAsync(async _ =>
        {
            await EnsureInitializedAsync();
            await _database.DeleteAsync(product);
        }, cancellationToken);
    }
}
