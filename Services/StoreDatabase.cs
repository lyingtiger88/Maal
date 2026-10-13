using AdvancedShoppingApp.Models;
using SQLite;

namespace AdvancedShoppingApp.Services;

public sealed class StoreDatabase
{
    private readonly SQLiteAsyncConnection _db;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private bool _initialized;

    public StoreDatabase()
    {
        var path = Path.Combine(FileSystem.AppDataDirectory, "advancedshoppingapp.db3");
        _db = new SQLiteAsyncConnection(path);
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