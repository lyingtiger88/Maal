using AdvancedShoppingApp.Models;
using SQLite;
using System.Security.Cryptography;
using System.IO.Compression;
using System.Globalization;

namespace AdvancedShoppingApp.Services;

public sealed class StoreDatabase
{
    private const string ZarrIntegrationEnabledKey = "integration.zarr.enabled";
    private const string ZarrSalesWriteEnabledKey = "integration.zarr.salesWriteEnabled";
    private readonly SemaphoreSlim _zarrMappingLock = new(1, 1);
    private SQLiteAsyncConnection _db;
    private readonly string _dbPath;
    private readonly SubscriptionService _subscriptionService;
    private readonly SemaphoreSlim _backupLock = new(1, 1);
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private bool _initialized;

    public StoreDatabase(SubscriptionService subscriptionService)
    {
        _subscriptionService = subscriptionService;
        _dbPath = Path.Combine(FileSystem.AppDataDirectory, "advancedshoppingapp.db3");
        _db = new SQLiteAsyncConnection(_dbPath);
    }

    private Task EnsureWriteAllowedAsync() => _subscriptionService.EnsureCanWriteAsync();

    public async Task InitializeAsync()
    {
        if (_initialized) return;
        await _initLock.WaitAsync();
        try
        {
            if (_initialized) return;
            await _db.CreateTableAsync<Product>();
            // SQLite CreateTableAsync does not reliably add fields to existing user databases.
            var columns = await _db.QueryAsync<ProductColumnInfo>("PRAGMA table_info(Products)");
            if (!columns.Any(x => x.name == "ImageFileName"))
                await _db.ExecuteAsync("ALTER TABLE Products ADD COLUMN ImageFileName TEXT NOT NULL DEFAULT ''");
            if (!columns.Any(x => x.name == "IconGlyph"))
                await _db.ExecuteAsync("ALTER TABLE Products ADD COLUMN IconGlyph TEXT NOT NULL DEFAULT '📦'");
            await _db.CreateTableAsync<Sale>();
            var saleColumns = await _db.QueryAsync<SaleColumnInfo>("PRAGMA table_info(Sales)");
            if (!saleColumns.Any(x => x.name == "TaxAmount"))
                await _db.ExecuteAsync("ALTER TABLE Sales ADD COLUMN TaxAmount REAL NOT NULL DEFAULT 0");
            if (!saleColumns.Any(x => x.name == "CustomerId"))
                await _db.ExecuteAsync("ALTER TABLE Sales ADD COLUMN CustomerId INTEGER NULL");
            if (!saleColumns.Any(x => x.name == "OrderType"))
                await _db.ExecuteAsync("ALTER TABLE Sales ADD COLUMN OrderType TEXT NOT NULL DEFAULT 'InStore'");
            await _db.CreateTableAsync<SaleItem>();
            await _db.CreateTableAsync<AppSetting>();
            await _db.CreateTableAsync<LocalAccount>();
            await _db.CreateTableAsync<Customer>();
            await _db.CreateTableAsync<CustomerQueueEntry>();
            await _db.CreateTableAsync<CustomerLedgerEntry>();
            await _db.CreateTableAsync<ProductCategory>();
            await _db.CreateTableAsync<ShiftDefinition>();
            await _db.CreateTableAsync<ShiftAttendance>();
            await _db.CreateTableAsync<StockMovement>();
            await _db.CreateTableAsync<ZarrProductSnapshot>();
            await _db.CreateTableAsync<ZarrProductMapping>();
            await _db.CreateTableAsync<ZarrSaleOutbox>();
            var zarrOutboxColumns = await _db.QueryAsync<SaleColumnInfo>("PRAGMA table_info(ZarrSaleOutbox)");
            if (!zarrOutboxColumns.Any(x => x.name == "CompanyId"))
                await _db.ExecuteAsync("ALTER TABLE ZarrSaleOutbox ADD COLUMN CompanyId TEXT NOT NULL DEFAULT ''");
            if (!zarrOutboxColumns.Any(x => x.name == "WarehouseId"))
                await _db.ExecuteAsync("ALTER TABLE ZarrSaleOutbox ADD COLUMN WarehouseId TEXT NOT NULL DEFAULT ''");
            await _db.CreateTableAsync<StoreExpense>();
            await _db.CreateTableAsync<StoreReminder>();
            var categorySeed = await _db.Table<AppSetting>()
                .Where(x => x.Key == "catalog.defaultCategoriesSeeded")
                .FirstOrDefaultAsync();
            if (categorySeed is null)
            {
                foreach (var categoryName in new[] { "کنسروها", "حبوبات", "لبنیات", "نوشیدنی‌ها", "تنقلات", "مواد شوینده", "برنج و غلات", "روغن و چاشنی", "مواد پروتئینی", "بهداشت شخصی" })
                {
                    if (await _db.Table<ProductCategory>().Where(x => x.Name == categoryName).CountAsync() == 0)
                        await _db.InsertAsync(new ProductCategory { Name = categoryName });
                }
                await _db.InsertAsync(new AppSetting { Key = "catalog.defaultCategoriesSeeded", Value = "true" });
            }

            var shiftSeed = await _db.Table<AppSetting>()
                .Where(x => x.Key == "shifts.defaultDefinitionsSeeded")
                .FirstOrDefaultAsync();
            if (shiftSeed is null)
            {
                if (await _db.Table<ShiftDefinition>().CountAsync() == 0)
                {
                    await _db.InsertAllAsync(new[]
                    {
                        new ShiftDefinition { Name = "شیفت صبح", StartTime = "08:00", EndTime = "16:00" },
                        new ShiftDefinition { Name = "شیفت عصر", StartTime = "16:00", EndTime = "00:00" },
                        new ShiftDefinition { Name = "شیفت شب", StartTime = "00:00", EndTime = "08:00" }
                    });
                }
                await _db.InsertAsync(new AppSetting { Key = "shifts.defaultDefinitionsSeeded", Value = "true" });
            }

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
    private sealed class ProductColumnInfo { public string name { get; set; } = ""; }
    private sealed class SaleColumnInfo { public string name { get; set; } = ""; }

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
        await EnsureWriteAllowedAsync();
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

    public async Task<string> CreateFullBackupAsync()
    {
        var dbSnapshot = await CreateBackupAsync();
        var folder = Path.Combine(FileSystem.AppDataDirectory, "Backups");
        var archive = Path.Combine(folder, "AdvancedShoppingApp-Full-" +
            DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N")[..6] + ".zip");
        using (var zip = ZipFile.Open(archive, ZipArchiveMode.Create))
        {
            zip.CreateEntryFromFile(dbSnapshot, "database/advancedshoppingapp.db3", CompressionLevel.Optimal);
            var photoDirectory = Path.Combine(FileSystem.AppDataDirectory, "ProductImages");
            if (Directory.Exists(photoDirectory))
                foreach (var photo in Directory.GetFiles(photoDirectory))
                    zip.CreateEntryFromFile(photo, "product-images/" + Path.GetFileName(photo), CompressionLevel.Optimal);
            var invoices = Path.Combine(FileSystem.AppDataDirectory, "Invoices");
            if (Directory.Exists(invoices))
                foreach (var file in Directory.GetFiles(invoices, "*", SearchOption.TopDirectoryOnly))
                    zip.CreateEntryFromFile(file, "invoices/" + Path.GetFileName(file), CompressionLevel.Optimal);
        }
        return archive;
    }

    public async Task RestoreFullBackupAsync(string source)
    {
        await EnsureWriteAllowedAsync();
        if (!source.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            await RestoreBackupAsync(source);
            return;
        }
        var work = Path.Combine(FileSystem.CacheDirectory, "restore-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(work);
        try
        {
            using var zip = ZipFile.OpenRead(source);
            var entry = zip.GetEntry("database/advancedshoppingapp.db3")
                ?? throw new InvalidDataException("دیتابیس در فایل پشتیبان وجود ندارد.");
            var staged = Path.Combine(work, "database.db3");
            entry.ExtractToFile(staged);
            ValidateBackup(staged);
            await RestoreBackupAsync(staged);
            var photoDirectory = Path.Combine(FileSystem.AppDataDirectory, "ProductImages");
            Directory.CreateDirectory(photoDirectory);
            foreach (var item in zip.Entries)
            {
                if (!item.FullName.StartsWith("product-images/", StringComparison.Ordinal) || string.IsNullOrEmpty(item.Name)) continue;
                if (item.Name != Path.GetFileName(item.FullName)) continue;
                item.ExtractToFile(Path.Combine(photoDirectory, item.Name), true);
            }
            var invoices = Path.Combine(FileSystem.AppDataDirectory, "Invoices");
            Directory.CreateDirectory(invoices);
            foreach (var item in zip.Entries)
            {
                if (!item.FullName.StartsWith("invoices/", StringComparison.Ordinal) || string.IsNullOrEmpty(item.Name)) continue;
                if (item.Name != Path.GetFileName(item.FullName)) continue;
                var target = Path.Combine(invoices, item.Name);
                item.ExtractToFile(target, true);
            }
        }
        finally { Directory.Delete(work, true); }
    }

    public async Task AddExpenseAsync(decimal amount, string description)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();
        if(amount<=0) throw new ArgumentOutOfRangeException(nameof(amount));
        await _db.InsertAsync(new StoreExpense {Amount=amount,Description=description.Trim()});
    }

    public async Task<decimal> GetExpensesTotalAsync(DateTime fromLocal, DateTime toLocal)
    {
        await InitializeAsync();
        var fromUtc=fromLocal.ToUniversalTime();
        var toUtc=toLocal.ToUniversalTime();
        var list=await _db.Table<StoreExpense>().Where(x=>x.CreatedUtc>=fromUtc && x.CreatedUtc<toUtc).ToListAsync();
        return list.Sum(x=>x.Amount);
    }

    public async Task AddReminderAsync(string description, DateTime dueLocal)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();
        if(string.IsNullOrWhiteSpace(description)) throw new ArgumentException("متن یادآوری الزامی است.");
        await _db.InsertAsync(new StoreReminder {Description=description.Trim(),DueUtc=dueLocal.ToUniversalTime()});
    }

    public async Task<List<StoreReminder>> GetPendingRemindersAsync()
    {
        await InitializeAsync();
        return await _db.Table<StoreReminder>().Where(x=>!x.IsCompleted).OrderBy(x=>x.DueUtc).ToListAsync();
    }

    public async Task CompleteReminderAsync(int id)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();
        var reminder=await _db.FindAsync<StoreReminder>(id);
        if(reminder is null) return;
        reminder.IsCompleted=true;
        await _db.UpdateAsync(reminder);
    }

    public async Task<string?> GetSettingAsync(string key)
    {
        await InitializeAsync();
        return (await _db.Table<AppSetting>().Where(s => s.Key == key).FirstOrDefaultAsync())?.Value;
    }

    public async Task SetSettingAsync(string key, string value)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();
        await _db.InsertOrReplaceAsync(new AppSetting { Key = key, Value = value });
    }

    public async Task ReplaceZarrSnapshotAsync(IReadOnlyList<ZarrProductSnapshot> snapshots)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();
        await _db.RunInTransactionAsync(connection =>
        {
            connection.DeleteAll<ZarrProductSnapshot>();
            if (snapshots.Count > 0)
                connection.InsertAll(snapshots);
        });
    }

    public async Task<List<ZarrProductSnapshot>> GetZarrSnapshotAsync()
    {
        await InitializeAsync();
        return await _db.Table<ZarrProductSnapshot>()
            .OrderBy(x => x.Name)
            .ToListAsync();
    }

    public async Task ClearZarrSnapshotAsync()
    {
        // Removing a cached external snapshot is a privacy/connection action,
        // not a sale or accounting write, so it remains available after expiry.
        await InitializeAsync();
        await _db.DeleteAllAsync<ZarrProductSnapshot>();
    }

    public async Task<bool> HasAccountAsync()
    {
        await InitializeAsync();
        return await _db.Table<LocalAccount>().CountAsync() > 0;
    }

    public async Task CreateLocalAccountAsync(string username, string displayName, string password)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();
        username = username.Trim().ToLowerInvariant();
        if (username.Length < 3 || password.Length < 8)
            throw new ArgumentException("نام کاربری حداقل ۳ و رمز عبور حداقل ۸ کاراکتر باشد.");
        if (await _db.Table<LocalAccount>().Where(a => a.Username == username).CountAsync() > 0)
            throw new InvalidOperationException("این نام کاربری قبلاً ثبت شده است.");
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 210000, HashAlgorithmName.SHA256, 32);
        await _db.InsertAsync(new LocalAccount
        {
            Username = username, DisplayName = displayName.Trim(),
            PasswordSalt = Convert.ToBase64String(salt),
            PasswordHash = Convert.ToBase64String(hash)
        });
        await _db.InsertOrReplaceAsync(new AppSetting { Key = "startup.mode", Value = "account" });
    }

    public async Task<bool> VerifyAccountAsync(string username, string password)
    {
        await InitializeAsync();
        var name = username.Trim().ToLowerInvariant();
        var account = await _db.Table<LocalAccount>().Where(a => a.Username == name).FirstOrDefaultAsync();
        if (account is null) return false;
        var salt = Convert.FromBase64String(account.PasswordSalt);
        var expected = Convert.FromBase64String(account.PasswordHash);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 210000, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }

    public async Task<List<ProductCategory>> GetCategoriesAsync()
    {
        await InitializeAsync();
        return await _db.Table<ProductCategory>().OrderBy(x=>x.Name).ToListAsync();
    }
    public async Task AddCategoryAsync(string name)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();
        name=name.Trim();
        if (name.Length==0) throw new ArgumentException("نام دسته الزامی است.");
        if (await _db.Table<ProductCategory>().Where(x=>x.Name==name).CountAsync()>0)
            throw new InvalidOperationException("دسته‌بندی تکراری است.");
        await _db.InsertAsync(new ProductCategory {Name=name});
    }
    public async Task RenameCategoryAsync(int id,string newName)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();
        newName=newName.Trim();
        if(newName.Length==0) throw new ArgumentException("نام دسته الزامی است.");
        var cat=await _db.FindAsync<ProductCategory>(id) ?? throw new InvalidOperationException("دسته پیدا نشد.");
        if(await _db.Table<ProductCategory>().Where(x=>x.Name==newName && x.Id!=id).CountAsync()>0)
            throw new InvalidOperationException("نام تکراری است.");
        var oldName=cat.Name;
        await _db.RunInTransactionAsync(conn=>{
            cat.Name=newName;conn.Update(cat);
            foreach(var p in conn.Table<Product>().Where(x=>x.Category==oldName).ToList()) {p.Category=newName;conn.Update(p);}
        });
    }

    public async Task DeleteCategoryAsync(int id)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();
        var category = await _db.FindAsync<ProductCategory>(id)
            ?? throw new InvalidOperationException("دسته‌بندی پیدا نشد.");

        // Keep products and sales intact; products in this category become uncategorized.
        await _db.RunInTransactionAsync(conn =>
        {
            foreach (var product in conn.Table<Product>().Where(x => x.Category == category.Name).ToList())
            {
                product.Category = string.Empty;
                product.UpdatedAtUtc = DateTime.UtcNow;
                conn.Update(product);
            }
            conn.Delete(category);
        });
    }

    public async Task<List<ShiftDefinition>> GetShiftDefinitionsAsync()
    {
        await InitializeAsync();
        return await _db.Table<ShiftDefinition>()
            .Where(x => x.IsActive)
            .OrderBy(x => x.StartTime)
            .ToListAsync();
    }

    public async Task<int> SaveShiftDefinitionAsync(ShiftDefinition shift)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();

        shift.Name = shift.Name?.Trim() ?? string.Empty;
        shift.StartTime = NormalizeShiftTime(shift.StartTime);
        shift.EndTime = NormalizeShiftTime(shift.EndTime);

        if (shift.Name.Length == 0)
            throw new ArgumentException("نام شیفت الزامی است.");
        if (shift.StartTime == shift.EndTime)
            throw new ArgumentException("ساعت شروع و پایان شیفت نمی‌تواند یکسان باشد.");
        if (shift.HourlyWage < 0)
            throw new ArgumentOutOfRangeException(nameof(shift.HourlyWage), "دستمزد ساعتی نمی‌تواند منفی باشد.");

        var duplicate = await _db.Table<ShiftDefinition>()
            .Where(x => x.Name == shift.Name && x.Id != shift.Id)
            .CountAsync();
        if (duplicate > 0)
            throw new InvalidOperationException("نام این شیفت قبلاً ثبت شده است.");

        if (shift.Id == 0)
        {
            shift.IsActive = true;
            return await _db.InsertAsync(shift);
        }

        var existing = await _db.FindAsync<ShiftDefinition>(shift.Id)
            ?? throw new InvalidOperationException("شیفت موردنظر پیدا نشد.");
        existing.Name = shift.Name;
        existing.StartTime = shift.StartTime;
        existing.EndTime = shift.EndTime;
        existing.HourlyWage = shift.HourlyWage;
        existing.IsActive = true;
        await _db.UpdateAsync(existing);
        return existing.Id;
    }

    public async Task DeleteShiftDefinitionAsync(int id)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();
        var shift = await _db.FindAsync<ShiftDefinition>(id)
            ?? throw new InvalidOperationException("شیفت موردنظر پیدا نشد.");

        var openAttendance = await _db.Table<ShiftAttendance>()
            .Where(x => x.ShiftDefinitionId == id && x.EndedAtLocal == null)
            .CountAsync();
        if (openAttendance > 0)
            throw new InvalidOperationException("این شیفت در حال اجراست. ابتدا پایان شیفت را ثبت کنید.");

        // Attendance rows keep a snapshot of the shift name, times and wage.
        await _db.DeleteAsync(shift);
    }

    public async Task<ShiftAttendance?> GetOpenShiftAttendanceAsync()
    {
        await InitializeAsync();
        return await _db.Table<ShiftAttendance>()
            .Where(x => x.EndedAtLocal == null)
            .OrderByDescending(x => x.StartedAtLocal)
            .FirstOrDefaultAsync();
    }

    public async Task<List<ShiftAttendance>> GetOpenShiftAttendancesAsync()
    {
        await InitializeAsync();
        return await _db.Table<ShiftAttendance>()
            .Where(x => x.EndedAtLocal == null)
            .OrderByDescending(x => x.StartedAtLocal)
            .ToListAsync();
    }

    public async Task<List<ShiftAttendance>> GetShiftAttendancesAsync(int limit = 250)
    {
        await InitializeAsync();
        limit = Math.Clamp(limit, 1, 2000);
        return await _db.Table<ShiftAttendance>()
            .OrderByDescending(x => x.StartedAtLocal)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<int> StartShiftAsync(int shiftId, string employeeName)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();
        employeeName = employeeName?.Trim() ?? string.Empty;
        if (employeeName.Length == 0)
            throw new ArgumentException("نام صندوقدار یا کارمند را وارد کنید.");

        var shift = await _db.FindAsync<ShiftDefinition>(shiftId);
        if (shift is null || !shift.IsActive)
            throw new InvalidOperationException("شیفت انتخاب‌شده فعال نیست.");

        var open = await _db.Table<ShiftAttendance>()
            .Where(x => x.EndedAtLocal == null && x.EmployeeName == employeeName)
            .FirstOrDefaultAsync();
        if (open is not null)
            throw new InvalidOperationException("برای این کارمند یک شیفت باز وجود دارد. ابتدا آن را ببندید.");

        return await _db.InsertAsync(new ShiftAttendance
        {
            ShiftDefinitionId = shift.Id,
            ShiftName = shift.Name,
            PlannedStartTime = shift.StartTime,
            PlannedEndTime = shift.EndTime,
            EmployeeName = employeeName,
            StartedAtLocal = DateTime.Now,
            HourlyWage = shift.HourlyWage
        });
    }

    public async Task<ShiftAttendance> EndShiftAsync(int attendanceId)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();
        var attendance = await _db.FindAsync<ShiftAttendance>(attendanceId)
            ?? throw new InvalidOperationException("رکورد شیفت پیدا نشد.");
        if (attendance.EndedAtLocal.HasValue)
            throw new InvalidOperationException("این شیفت قبلاً بسته شده است.");

        var endedAt = DateTime.Now;
        var workedMinutes = Math.Max(0, (int)Math.Round(
            (endedAt - attendance.StartedAtLocal).TotalMinutes,
            MidpointRounding.AwayFromZero));

        attendance.EndedAtLocal = endedAt;
        attendance.WorkedMinutes = workedMinutes;
        attendance.WageAmount = decimal.Round(
            attendance.HourlyWage * workedMinutes / 60m,
            2,
            MidpointRounding.AwayFromZero);
        await _db.UpdateAsync(attendance);
        return attendance;
    }

    private static string NormalizeShiftTime(string? value)
    {
        if (!TimeSpan.TryParse(value, CultureInfo.InvariantCulture, out var time) ||
            time < TimeSpan.Zero || time >= TimeSpan.FromDays(1))
            throw new ArgumentException("ساعت شیفت معتبر نیست.");
        return time.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
    }
    public async Task RecordStockMovementAsync(int productId,string type,int quantity,string destination,string notes)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();
        if(quantity<=0) throw new ArgumentException("تعداد باید مثبت باشد.");
        if(type is not ("Transfer" or "Damage" or "Return" or "Restock")) throw new ArgumentException("نوع عملیات نامعتبر است.");
        await _db.RunInTransactionAsync(conn=>{
            var p=conn.Find<Product>(productId) ?? throw new InvalidOperationException("کالا پیدا نشد.");
            int delta=type is "Return" or "Restock" ? quantity : -quantity;
            if(delta<0 && p.StockQuantity<quantity) throw new InvalidOperationException("موجودی کالا کافی نیست.");
            p.StockQuantity+=delta;p.UpdatedAtUtc=DateTime.UtcNow;conn.Update(p);
            conn.Insert(new StockMovement {ProductId=p.Id,Type=type,Quantity=quantity,Destination=destination.Trim(),Notes=notes.Trim()});
        });
    }
    public async Task<List<StockMovement>> GetStockMovementsAsync(int productId)
    {
        await InitializeAsync();
        return await _db.Table<StockMovement>().Where(x=>x.ProductId==productId).OrderByDescending(x=>x.CreatedUtc).ToListAsync();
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
        await EnsureWriteAllowedAsync();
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
        await EnsureWriteAllowedAsync();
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

    public async Task<Sale> CompleteCartAsync(
        IReadOnlyList<CartLine> lines,
        string paymentMethod = "POS",
        int? customerId = null,
        decimal discountAmount = 0,
        decimal taxRatePercent = 0,
        string orderType = "InStore")
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();

        if (lines.Count == 0) throw new InvalidOperationException("سبد خرید خالی است.");
        if (paymentMethod == "Credit" && customerId is null)
            throw new InvalidOperationException("برای فروش نسیه، مشتری انتخاب کنید.");
        if (paymentMethod is not ("POS" or "Cash" or "Credit"))
            throw new ArgumentException("روش پرداخت نامعتبر است.", nameof(paymentMethod));
        if (lines.Any(x => x.Quantity <= 0 || x.UnitPrice < 0))
            throw new InvalidOperationException("تعداد یا قیمت نامعتبر است.");
        if (lines.GroupBy(x => x.ProductId).Any(g => g.Count() > 1))
            throw new InvalidOperationException("کالای تکراری در سبد خرید.");
        if (discountAmount < 0)
            throw new ArgumentOutOfRangeException(nameof(discountAmount), "تخفیف نمی‌تواند منفی باشد.");
        if (taxRatePercent < 0 || taxRatePercent > 100)
            throw new ArgumentOutOfRangeException(nameof(taxRatePercent), "نرخ مالیات باید بین صفر تا صد باشد.");
        if (orderType is not ("InStore" or "Takeaway" or "Delivery"))
            throw new ArgumentException("نوع سفارش نامعتبر است.", nameof(orderType));

        var subtotal = lines.Sum(x => x.Total);
        if (discountAmount > subtotal)
            throw new InvalidOperationException("تخفیف نمی‌تواند از جمع جزء بیشتر باشد.");

        var taxableAmount = subtotal - discountAmount;
        var taxAmount = decimal.Round(taxableAmount * taxRatePercent / 100m, 0, MidpointRounding.AwayFromZero);
        var sale = new Sale
        {
            InvoiceNumber = $"INV-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            SoldAtUtc = DateTime.UtcNow,
            PaymentMethod = paymentMethod,
            CustomerId = customerId,
            OrderType = orderType,
            DiscountAmount = discountAmount,
            TaxAmount = taxAmount,
            TotalAmount = taxableAmount + taxAmount
        };

        await _db.RunInTransactionAsync(conn =>
        {
            if (customerId.HasValue && conn.Find<Customer>(customerId.Value) is null)
                throw new InvalidOperationException("مشتری انتخاب‌شده دیگر وجود ندارد.");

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

            var remainingDiscount = discountAmount;
            for (var index = 0; index < items.Count; index++)
            {
                var item = items[index];
                var lineGross = item.UnitPriceAtSale * item.Quantity;
                var allocated = index == items.Count - 1
                    ? remainingDiscount
                    : subtotal == 0 ? 0
                    : decimal.Round(discountAmount * lineGross / subtotal, 0, MidpointRounding.AwayFromZero);
                allocated = Math.Clamp(allocated, 0, Math.Min(lineGross, remainingDiscount));
                item.LineDiscount = allocated;
                remainingDiscount -= allocated;
            }

            sale.TotalCost = items.Sum(i => i.UnitCostAtSale * i.Quantity);
            conn.Insert(sale);

            if (paymentMethod == "Credit")
            {
                conn.Insert(new CustomerLedgerEntry
                {
                    CustomerId = customerId!.Value,
                    Amount = sale.TotalAmount,
                    Description = "فروش نسیه - " + sale.InvoiceNumber,
                    SaleId = sale.Id
                });
            }

            foreach (var item in items)
            {
                item.SaleId = sale.Id;
                conn.Insert(item);
            }

            if (conn.Find<AppSetting>(ZarrIntegrationEnabledKey)?.Value == "true" &&
                conn.Find<AppSetting>(ZarrSalesWriteEnabledKey)?.Value == "true")
            {
                var linkedSnapshot = conn.Table<ZarrProductSnapshot>().FirstOrDefault();
                conn.Insert(new ZarrSaleOutbox
                {
                    SaleId = sale.Id,
                    ExternalSaleId = Guid.NewGuid().ToString("N"),
                    CompanyId = linkedSnapshot?.CompanyId ?? string.Empty,
                    WarehouseId = linkedSnapshot?.WarehouseId ?? string.Empty,
                    Status = "Pending",
                    CreatedUtc = DateTime.UtcNow
                });
            }
        });

        return sale;
    }

    public async Task<Sale> CreateManualCustomerInvoiceAsync(
        int customerId,
        decimal amount,
        string description,
        DateTime soldAtUtc,
        string paymentMethod)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();

        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount), "مبلغ فاکتور باید بیشتر از صفر باشد.");
        if (paymentMethod is not ("Cash" or "Credit"))
            throw new ArgumentException("روش تسویه فاکتور نامعتبر است.", nameof(paymentMethod));

        var details = string.IsNullOrWhiteSpace(description) ? "فاکتور دستی مشتری" : description.Trim();
        var utcDate = soldAtUtc.Kind == DateTimeKind.Utc ? soldAtUtc : soldAtUtc.ToUniversalTime();
        var sale = new Sale
        {
            InvoiceNumber = $"INV-MAN-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..5].ToUpperInvariant()}",
            SoldAtUtc = utcDate,
            TotalAmount = amount,
            TotalCost = 0,
            CustomerId = customerId,
            PaymentMethod = paymentMethod,
            OrderType = "InStore"
        };

        await _db.RunInTransactionAsync(conn =>
        {
            if (conn.Find<Customer>(customerId) is null)
                throw new InvalidOperationException("مشتری انتخاب‌شده دیگر وجود ندارد.");

            conn.Insert(sale);
            conn.Insert(new SaleItem
            {
                SaleId = sale.Id,
                ProductId = 0,
                ProductName = details,
                Quantity = 1,
                UnitCostAtSale = 0,
                UnitPriceAtSale = amount,
                LineDiscount = 0
            });

            if (paymentMethod == "Credit")
            {
                conn.Insert(new CustomerLedgerEntry
                {
                    CustomerId = customerId,
                    Amount = amount,
                    Description = "فروش نسیه - " + sale.InvoiceNumber + " - " + details,
                    SaleId = sale.Id,
                    CreatedUtc = utcDate
                });
            }
        });

        return sale;
    }

    public async Task<int> AddCustomerToQueueAsync(int customerId)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();
        if (await _db.FindAsync<Customer>(customerId) is null)
            throw new InvalidOperationException("مشتری یافت نشد.");

        var alreadyQueued = await _db.Table<CustomerQueueEntry>()
            .Where(x => x.CustomerId == customerId && (x.Status == "Waiting" || x.Status == "InProgress"))
            .CountAsync();
        if (alreadyQueued > 0)
            throw new InvalidOperationException("این مشتری از قبل در صف قرار دارد.");

        return await _db.InsertAsync(new CustomerQueueEntry
        {
            CustomerId = customerId,
            CreatedUtc = DateTime.UtcNow,
            Status = "Waiting"
        });
    }

    public async Task<List<CustomerQueueEntry>> GetCustomerQueueAsync()
    {
        await InitializeAsync();
        var entries = await _db.Table<CustomerQueueEntry>()
            .Where(x => x.Status == "Waiting" || x.Status == "InProgress")
            .OrderBy(x => x.CreatedUtc)
            .ToListAsync();
        var customers = await GetCustomersAsync();
        foreach (var entry in entries)
            entry.CustomerName = customers.FirstOrDefault(x => x.Id == entry.CustomerId)?.Name ?? "مشتری حذف‌شده";
        return entries;
    }

    public async Task SetQueueCustomerActiveAsync(int queueEntryId)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();
        await _db.RunInTransactionAsync(conn =>
        {
            var selected = conn.Find<CustomerQueueEntry>(queueEntryId)
                ?? throw new InvalidOperationException("مشتری صف پیدا نشد.");
            foreach (var active in conn.Table<CustomerQueueEntry>().Where(x => x.Status == "InProgress").ToList())
            {
                active.Status = "Waiting";
                conn.Update(active);
            }
            selected.Status = "InProgress";
            conn.Update(selected);
        });
    }

    public async Task CompleteQueueCustomerAsync(int queueEntryId)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();
        await _db.DeleteAsync<CustomerQueueEntry>(queueEntryId);
    }

    public async Task<int> SaveCustomerAsync(Customer customer)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();
        if (string.IsNullOrWhiteSpace(customer.Name)) throw new ArgumentException("نام مشتری الزامی است.");
        return customer.Id==0 ? await _db.InsertAsync(customer) : await _db.UpdateAsync(customer);
    }
    public async Task<List<Customer>> GetCustomersAsync()
    {
        await InitializeAsync();
        return await _db.Table<Customer>().OrderBy(c=>c.Name).ToListAsync();
    }
    public async Task<List<CustomerLedgerEntry>> GetCustomerLedgerAsync(int customerId)
    {
        await InitializeAsync();
        return await _db.Table<CustomerLedgerEntry>().Where(x=>x.CustomerId==customerId).ToListAsync();
    }

    public async Task<List<CustomerLedgerEntry>> GetAllCustomerLedgerEntriesAsync()
    {
        await InitializeAsync();
        return await _db.Table<CustomerLedgerEntry>()
            .OrderByDescending(x => x.CreatedUtc)
            .ToListAsync();
    }

    public async Task<List<Sale>> GetCustomerSalesAsync(int customerId)
    {
        await InitializeAsync();
        return await _db.Table<Sale>()
            .Where(x => x.CustomerId == customerId)
            .OrderByDescending(x => x.SoldAtUtc)
            .ToListAsync();
    }

    public async Task<List<SaleItem>> GetCustomerSaleItemsAsync(int customerId)
    {
        await InitializeAsync();
        return await _db.QueryAsync<SaleItem>(
            "SELECT SaleItems.* FROM SaleItems INNER JOIN Sales ON Sales.Id = SaleItems.SaleId WHERE Sales.CustomerId = ? ORDER BY Sales.SoldAtUtc DESC",
            customerId);
    }
    public async Task AddCustomerLedgerEntryAsync(int customerId, decimal amount, string description, DateTime? createdUtc = null)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();
        if (amount == 0) throw new ArgumentException("مبلغ نباید صفر باشد.");
        if (await _db.FindAsync<Customer>(customerId) is null) throw new InvalidOperationException("مشتری یافت نشد.");
        await _db.InsertAsync(new CustomerLedgerEntry
        {
            CustomerId = customerId,
            Amount = amount,
            Description = description.Trim(),
            CreatedUtc = createdUtc ?? DateTime.UtcNow
        });
    }
    public async Task<List<(Customer Customer, decimal Balance)>> GetDebtorBalancesAsync()
    {
        await InitializeAsync();
        var clients=await GetCustomersAsync();
        var entries=await _db.Table<CustomerLedgerEntry>().ToListAsync();
        return clients.Select(c=>(Customer:c,Balance:entries.Where(x=>x.CustomerId==c.Id).Sum(x=>x.Amount)))
            .Where(x=>x.Balance>0).OrderByDescending(x=>x.Balance).ToList();
    }
    public async Task<List<SaleItem>> GetSaleItemsAsync(int saleId)
    {
        await InitializeAsync();
        return await _db.Table<SaleItem>().Where(x => x.SaleId == saleId).ToListAsync();
    }
    public async Task<Sale?> GetSaleAsync(int saleId)
    {
        await InitializeAsync();
        return await _db.FindAsync<Sale>(saleId);
    }

    public async Task<List<ZarrProductMapping>> GetZarrProductMappingsAsync()
    {
        await InitializeAsync();
        return await _db.Table<ZarrProductMapping>().ToListAsync();
    }

    public async Task ClearZarrProductMappingsAsync()
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();
        await _db.DeleteAllAsync<ZarrProductMapping>();
    }

    public async Task SaveZarrProductMappingAsync(string externalProductId, int localProductId)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();

        var remote = await _db.FindAsync<ZarrProductSnapshot>(externalProductId);
        if (remote is null)
            throw new InvalidOperationException("کالای زر در snapshot فعلی پیدا نشد.");

        var local = await _db.FindAsync<Product>(localProductId);
        if (local is null)
            throw new InvalidOperationException("کالای محلی انتخاب‌شده پیدا نشد.");

        var existingExternal = await _db.FindAsync<ZarrProductMapping>(externalProductId);
        if (existingExternal is not null)
        {
            if (existingExternal.LocalProductId != localProductId)
                throw new InvalidOperationException("این کالای زر قبلاً به کالای محلی دیگری متصل شده است.");
            existingExternal.MappingSource = "Manual";
            existingExternal.UpdatedUtc = DateTime.UtcNow;
            await _db.UpdateAsync(existingExternal);
            return;
        }

        var existingLocal = await _db.Table<ZarrProductMapping>()
            .Where(x => x.LocalProductId == localProductId)
            .FirstOrDefaultAsync();
        if (existingLocal is not null)
            throw new InvalidOperationException("این کالای محلی قبلاً به کالای دیگری در زر متصل شده است.");

        await _db.InsertAsync(new ZarrProductMapping
        {
            ExternalProductId = externalProductId,
            LocalProductId = localProductId,
            MappingSource = "Manual",
            UpdatedUtc = DateTime.UtcNow
        });
    }

    public async Task<int> AutoMapZarrProductsAsync(IReadOnlyList<ZarrProductSnapshot> snapshots)
    {
        await _zarrMappingLock.WaitAsync();
        try
        {
            await EnsureWriteAllowedAsync();
            await InitializeAsync();

            var products = await _db.Table<Product>().ToListAsync();
            var existing = await _db.Table<ZarrProductMapping>().ToListAsync();
            var mappedExternalIds = existing
                .Select(x => x.ExternalProductId)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var usedLocalIds = existing.Select(x => x.LocalProductId).ToHashSet();
            var uniqueRemoteSkus = snapshots
                .Where(x => !string.IsNullOrWhiteSpace(x.Sku))
                .GroupBy(x => x.Sku.Trim(), StringComparer.OrdinalIgnoreCase)
                .Where(x => x.Count() == 1)
                .Select(x => x.Key)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var uniqueRemoteBarcodes = snapshots
                .Where(x => !string.IsNullOrWhiteSpace(x.Barcode))
                .GroupBy(x => x.Barcode.Trim(), StringComparer.OrdinalIgnoreCase)
                .Where(x => x.Count() == 1)
                .Select(x => x.Key)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var additions = new List<ZarrProductMapping>();

            foreach (var remote in snapshots)
            {
                if (mappedExternalIds.Contains(remote.ExternalProductId))
                    continue;

                var sku = remote.Sku?.Trim();
                var candidates = string.IsNullOrWhiteSpace(sku) || !uniqueRemoteSkus.Contains(sku)
                    ? new List<Product>()
                    : products.Where(x =>
                        !string.IsNullOrWhiteSpace(x.Sku) &&
                        string.Equals(x.Sku.Trim(), sku, StringComparison.OrdinalIgnoreCase))
                        .ToList();

                if (candidates.Count != 1 || usedLocalIds.Contains(candidates[0].Id))
                    candidates.Clear();

                if (candidates.Count == 0 &&
                    !string.IsNullOrWhiteSpace(remote.Barcode) &&
                    uniqueRemoteBarcodes.Contains(remote.Barcode.Trim()))
                {
                    var barcodeCandidates = products.Where(x =>
                        !string.IsNullOrWhiteSpace(x.Barcode) &&
                        string.Equals(x.Barcode.Trim(), remote.Barcode.Trim(), StringComparison.OrdinalIgnoreCase))
                        .ToList();

                    if (barcodeCandidates.Count == 1 &&
                        !usedLocalIds.Contains(barcodeCandidates[0].Id))
                    {
                        candidates = barcodeCandidates;
                    }
                }

                if (candidates.Count != 1)
                    continue;

                var mapping = new ZarrProductMapping
                {
                    ExternalProductId = remote.ExternalProductId,
                    LocalProductId = candidates[0].Id,
                    MappingSource = "Auto",
                    UpdatedUtc = DateTime.UtcNow
                };
                additions.Add(mapping);
                mappedExternalIds.Add(mapping.ExternalProductId);
                usedLocalIds.Add(mapping.LocalProductId);
            }

            if (additions.Count > 0)
                await _db.InsertAllAsync(additions);

            return additions.Count;
        }
        finally
        {
            _zarrMappingLock.Release();
        }
    }

    public async Task<List<ZarrSaleOutbox>> GetPendingZarrSalesAsync(int count = 100)
    {
        await InitializeAsync();
        return await _db.Table<ZarrSaleOutbox>()
            .Where(x => x.Status != "Synced")
            .OrderBy(x => x.CreatedUtc)
            .Take(Math.Clamp(count, 1, 250))
            .ToListAsync();
    }

    public async Task SetZarrSaleOutboxScopeAsync(int saleId, string companyId, string warehouseId)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();
        var row = await _db.FindAsync<ZarrSaleOutbox>(saleId);
        if (row is null)
            throw new InvalidOperationException("ردیف صف ارسال فروش پیدا نشد.");
        if (string.IsNullOrWhiteSpace(row.CompanyId))
            row.CompanyId = companyId;
        if (string.IsNullOrWhiteSpace(row.WarehouseId))
            row.WarehouseId = warehouseId;
        await _db.UpdateAsync(row);
    }

    public async Task UpdateZarrSaleOutboxAsync(
        int saleId,
        string status,
        string? error = null,
        string? invoiceId = null,
        string? invoiceNumber = null)
    {
        await EnsureWriteAllowedAsync();
        await InitializeAsync();
        var row = await _db.FindAsync<ZarrSaleOutbox>(saleId);
        if (row is null)
            throw new InvalidOperationException("ردیف صف ارسال فروش پیدا نشد.");
        row.Status = status;
        row.AttemptCount++;
        row.LastAttemptUtc = DateTime.UtcNow;
        row.LastError = error ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(invoiceId))
            row.ZarrInvoiceId = invoiceId;
        if (!string.IsNullOrWhiteSpace(invoiceNumber))
            row.ZarrInvoiceNumber = invoiceNumber;
        if (status == "Synced")
            row.SyncedUtc = DateTime.UtcNow;
        await _db.UpdateAsync(row);
    }


    public async Task<List<Sale>> GetRecentSalesAsync(int count = 10)
    {
        await InitializeAsync();
        return await _db.Table<Sale>()
            .OrderByDescending(s => s.SoldAtUtc)
            .Take(Math.Clamp(count, 1, 100))
            .ToListAsync();
    }

    public async Task<(decimal Pos, decimal Cash, decimal Credit, decimal Received)> GetPaymentSummaryAsync(DateTime fromLocal, DateTime toLocal)
    {
        await InitializeAsync();
        var fromUtc = fromLocal.ToUniversalTime();
        var toUtc = toLocal.ToUniversalTime();
        var sales = await _db.Table<Sale>().Where(s => s.SoldAtUtc >= fromUtc && s.SoldAtUtc < toUtc).ToListAsync();
        var pos = sales.Where(s => s.PaymentMethod == "POS").Sum(s => s.TotalAmount);
        var cash = sales.Where(s => s.PaymentMethod == "Cash").Sum(s => s.TotalAmount);
        var credit = sales.Where(s => s.PaymentMethod == "Credit").Sum(s => s.TotalAmount);
        return (pos, cash, credit, pos + cash);
    }

    public async Task<(decimal Sales, decimal Cost, decimal GrossProfit, int InvoiceCount)> GetSummaryAsync(DateTime fromLocal, DateTime toLocal)
    {
        await InitializeAsync();
        var fromUtc = fromLocal.ToUniversalTime();
        var toUtc = toLocal.ToUniversalTime();
        var sales = await _db.Table<Sale>().Where(s => s.SoldAtUtc >= fromUtc && s.SoldAtUtc < toUtc).ToListAsync();
        // VAT is collected on behalf of the tax authority and is not store revenue.
        var totalSales = sales.Sum(s => s.TotalAmount - s.TaxAmount);
        var totalCost = sales.Sum(s => s.TotalCost);
        return (totalSales, totalCost, totalSales - totalCost, sales.Count);
    }
}