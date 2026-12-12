using SQLite;
namespace AdvancedShoppingApp.Models;
[Table("ProductCategories")]
public class ProductCategory
{
 [PrimaryKey,AutoIncrement] public int Id {get;set;}
 [Unique] public string Name {get;set;} = "";
}
[Table("StockMovements")]
public class StockMovement
{
 [PrimaryKey,AutoIncrement] public int Id {get;set;}
 [Indexed] public int ProductId {get;set;}
 public DateTime CreatedUtc {get;set;} = DateTime.UtcNow;
 public string Type {get;set;} = ""; // Transfer, Damage, Return, Restock
 public int Quantity {get;set;}
 public string Destination {get;set;} = "";
 public string Notes {get;set;} = "";
}


[Table("ZarrProductSnapshots")]
public sealed class ZarrProductSnapshot
{
    [PrimaryKey]
    public string ExternalProductId { get; set; } = string.Empty;

    [Indexed]
    public string Sku { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    public string UnitName { get; set; } = string.Empty;
    public decimal SalesPrice { get; set; }
    public decimal? DefaultPurchasePrice { get; set; }
    public decimal WarehouseQuantity { get; set; }
    public decimal MinimumStock { get; set; }
    public bool IsLowStock { get; set; }
    public bool IsActive { get; set; }
    public string CompanyId { get; set; } = string.Empty;
    public string WarehouseId { get; set; } = string.Empty;
    public string WarehouseName { get; set; } = string.Empty;
    public DateTime SyncedAtUtc { get; set; } = DateTime.UtcNow;
}


[Table("ZarrProductMappings")]
public sealed class ZarrProductMapping
{
    [PrimaryKey]
    public string ExternalProductId { get; set; } = string.Empty;

    [Indexed(Unique = true)]
    public int LocalProductId { get; set; }

    public string MappingSource { get; set; } = "Auto";
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
}

[Table("ZarrSaleOutbox")]
public sealed class ZarrSaleOutbox
{
    [PrimaryKey]
    public int SaleId { get; set; }

    [Indexed(Unique = true)]
    public string ExternalSaleId { get; set; } = string.Empty;

    public string CompanyId { get; set; } = string.Empty;
    public string WarehouseId { get; set; } = string.Empty;

    [Indexed]
    public string Status { get; set; } = "Pending";

    public int AttemptCount { get; set; }
    public string LastError { get; set; } = string.Empty;
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LastAttemptUtc { get; set; }
    public DateTime? SyncedUtc { get; set; }
    public string ZarrInvoiceId { get; set; } = string.Empty;
    public string ZarrInvoiceNumber { get; set; } = string.Empty;
}
