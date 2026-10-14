using AdvancedShoppingApp.Models;
using SQLite;

namespace AdvancedShoppingApp.Services;

public sealed class StoreDatabase
{
    private SQLiteAsyncConnection _db;
    private readonly string _dbPath;
    private readonly SemaphoreSlim _backupLock = new(1, 1);
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private bool _initialized;

    public StoreDatabase()
    {
        _dbPath = Path.Combine(FileSystem.AppDataDirectory, "advancedshoppingapp.db3");
        _db = new SQLiteAsyncConnection(_dbPath);
    }

    public async Task InitializeAsync()
    {
        if (_initialized) return;
        await _initLock.WaitAsync();
        try
        {
            if (_initialized) return;
            await _db.CreateTableAsync<Product>();
            await _db.CreateTableAsync<Sale>();
            await _db.CreateTableAsync<SaleItem>();
            _initialized = true;
        }
        finally { _initLock.Release(); }
    }

    private static void ValidateBackup(string file)
    {
        using var conn = new SQLiteConnection(file, SQLiteOpenFlags.ReadOnly);
        var integrity = conn.ExecuteScalar<string>("PRAGMA integrity_check");
        if (!string.Equals(integrity, "ok", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("فایل دیتابیس آسیب دیده است: " + integrity);
        var tables = conn.Query<TableNameRow>("SELECT name FROM sqlite_master WHERE type='table'");
        foreach (var name in new[] { "Products", "Sales", "SaleItems" })
            if (!tables.Any(x => string.Equals(x.name, name, StringComparison.Ordinal)))
                throw new InvalidDataException("جدول مورد نیاز پیدا نشد: " + name);
        // These queries also verify the tables can be read.
        conn.ExecuteScalar<int>("SELECT COUNT(*) FROM Products");
        conn.ExecuteScalar<int>("SELECT COUNT(*) FROM Sales");
        conn.ExecuteScalar<int>("SELECT COUNT(*) FROM SaleItems");
    }

    private sealed class TableNameRow { public string name { get; set; } = ""; }

    public async Task<string> CreateBackupAsync()
    {
        await InitializeAsync();
        await _backupLock.WaitAsync();
        try
        {
            var folder = Path.Combine(FileSystem.AppDataDirectory, "Backups");
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, "AdvancedShoppingApp-" +
                DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N")[..6] + ".db3");
            // VACUUM INTO creates a consistent SQLite snapshot even in WAL mode.
            // SQLite cannot bind the path parameter in VACUUM INTO, so escape single quotes.
            await _db.ExecuteAsync("VACUUM INTO '" + file.Replace("'", "''") + "'");
            ValidateBackup(file);
            return file;
        }
        finally { _backupLock.Release(); }
    }

    public async Task RestoreBackupAsync(string sourceFile)
    {
        if (!File.Exists(sourceFile)) throw new FileNotFoundException("فایل پشتیبان یافت نشد.");
        await _backupLock.WaitAsync();
        try
        {
            var staged = _dbPath + ".incoming";
            var safety = _dbPath + ".before-restore";
            File.Copy(sourceFile, staged, true);
            try { ValidateBackup(staged); }
            catch { File.Delete(staged); throw; }

            await _db.CloseAsync();
            try
            {
                // Preserve the current DB until the replacement has been validated.
                if (File.Exists(safety)) File.Delete(safety);
                if (File.Exists(_dbPath)) File.Move(_dbPath, safety);
                File.Move(staged, _dbPath);
                // Clean stale WAL/SHM files only after the database has been closed.
                foreach (var suffix in new[] { "-wal", "-shm" })
                {
                    var sidecar = _dbPath + suffix;
                    if (File.Exists(sidecar)) File.Delete(sidecar);
                }
                ValidateBackup(_dbPath);
                _db = new SQLiteAsyncConnection(_dbPath);
                _initialized = false;
                await InitializeAsync();
            }
            catch
            {
                if (File.Exists(safety))
                {
                    if (File.Exists(_dbPath)) File.Delete(_dbPath);
                    File.Move(safety, _dbPath);
                }
                _db = new SQLiteAsyncConnection(_dbPath);
                _initialized = false;
                throw;
            }
            finally { if (File.Exists(staged)) File.Delete(staged); }
        }
        finally { _backupLock.Release(); }
    }

    public async Task<List<Product>> GetProductsAsync(string? search = null)
    {
        await InitializeAsync();
        var products = await _db.Table<Product>().OrderBy(p => p.Name).ToListAsync();
        if (string.IsNullOrWhiteSpace(search)) return products;
        var term = search.Trim();
        return products.Where(p =>
            p.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            p.Sku.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            p.Barcode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            p.QrCode.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    public async Task<int> SaveProductAsync(Product product)
    {
        await InitializeAsync();
        product.UpdatedAtUtc = DateTime.UtcNow;
        if (product.Id == 0)
        {
            product.CreatedAtUtc = DateTime.UtcNow;
            return await _db.InsertAsync(product);
        }
        return await _db.UpdateAsync(product);
    }

    public async Task<Product?> FindProductAsync(string code)
    {
        var matches = await GetProductsAsync(code);
        return matches.FirstOrDefault(p =>
            string.Equals(p.Barcode, code, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(p.QrCode, code, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(p.Sku, code, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<Sale> CompleteSaleAsync(Product product, int quantity, decimal? finalUnitPrice = null,
        decimal discount = 0, string paymentMethod = "Cash")
    {
        await InitializeAsync();
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");
        if (product.StockQuantity < quantity) throw new InvalidOperationException("Insufficient stock.");
        if (discount < 0) throw new ArgumentOutOfRangeException(nameof(discount));
        var price = finalUnitPrice ?? product.SellingPrice;
        if (price < 0) throw new ArgumentOutOfRangeException(nameof(finalUnitPrice));

        var sale = new Sale
        {
            InvoiceNumber = $"INV-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}",
            SoldAtUtc = DateTime.UtcNow,
            TotalAmount = price * quantity - discount,
            TotalCost = product.UnitCost * quantity,
            DiscountAmount = discount,
            PaymentMethod = paymentMethod
        };
        if (sale.TotalAmount < 0) throw new InvalidOperationException("Discount cannot exceed the line total.");

        await _db.RunInTransactionAsync(conn =>
        {
            var current = conn.Find<Product>(product.Id);
            if (current is null || current.StockQuantity < quantity)
                throw new InvalidOperationException("Stock changed or is insufficient. Refresh and try again.");
            current.StockQuantity -= quantity;
            current.UpdatedAtUtc = DateTime.UtcNow;
            conn.Update(current);
            conn.Insert(sale);
            conn.Insert(new SaleItem
            {
                SaleId = sale.Id,
                ProductId = current.Id,
                ProductName = current.Name,
                Quantity = quantity,
                UnitCostAtSale = current.UnitCost,
                UnitPriceAtSale = price,
                LineDiscount = discount
            });
        });
        return sale;
    }

    public async Task<Sale> CompleteCartAsync(IReadOnlyList<CartLine> lines)
    {
        await InitializeAsync();
        if (lines.Count == 0) throw new InvalidOperationException("سبد خرید خالی است.");
        if (lines.Any(x => x.Quantity <= 0 || x.UnitPrice < 0))
            throw new InvalidOperationException("تعداد یا قیمت نامعتبر است.");
        if (lines.GroupBy(x => x.ProductId).Any(g => g.Count() > 1))
            throw new InvalidOperationException("کالای تکراری در سبد خرید.");
        var sale = new Sale
        {
            InvoiceNumber = $"INV-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            SoldAtUtc = DateTime.UtcNow,
            PaymentMethod = "Cash"
        };
        await _db.RunInTransactionAsync(conn =>
        {
            var items = new List<SaleItem>();
            foreach (var line in lines)
            {
                var product = conn.Find<Product>(line.ProductId);
                if (product is null || product.StockQuantity < line.Quantity)
                    throw new InvalidOperationException($"موجودی کالا کافی نیست: {line.Name}");
                items.Add(new SaleItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Quantity = line.Quantity,
                    UnitCostAtSale = product.UnitCost,
                    UnitPriceAtSale = line.UnitPrice
                });
                product.StockQuantity -= line.Quantity;
                product.UpdatedAtUtc = DateTime.UtcNow;
                conn.Update(product);
            }
            sale.TotalAmount = items.Sum(i => i.LineTotal);
            sale.TotalCost = items.Sum(i => i.UnitCostAtSale * i.Quantity);
            conn.Insert(sale);
            foreach (var item in items)
            {
                item.SaleId = sale.Id;
                conn.Insert(item);
            }
        });
        return sale;
    }

    public async Task<List<SaleItem>> GetSaleItemsAsync(int saleId)
    {
        await InitializeAsync();
        return await _db.Table<SaleItem>().Where(x => x.SaleId == saleId).ToListAsync();
    }

    public async Task<List<Sale>> GetRecentSalesAsync(int count = 10)
    {
        await InitializeAsync();
        return await _db.Table<Sale>()
            .OrderByDescending(s => s.SoldAtUtc)
            .Take(Math.Clamp(count, 1, 100))
            .ToListAsync();
    }

    public async Task<(decimal Sales, decimal Cost, decimal GrossProfit, int InvoiceCount)> GetSummaryAsync(DateTime fromLocal, DateTime toLocal)
    {
        await InitializeAsync();
        var fromUtc = fromLocal.ToUniversalTime();
        var toUtc = toLocal.ToUniversalTime();
        var sales = await _db.Table<Sale>().Where(s => s.SoldAtUtc >= fromUtc && s.SoldAtUtc < toUtc).ToListAsync();
        var totalSales = sales.Sum(s => s.TotalAmount);
        var totalCost = sales.Sum(s => s.TotalCost);
        return (totalSales, totalCost, totalSales - totalCost, sales.Count);
    }
}