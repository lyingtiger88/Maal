using SQLite;

namespace AdvancedShoppingApp.Models;

[Table("Products")]
public class Product
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public string Name { get; set; } = string.Empty;

    [Indexed]
    public string Sku { get; set; } = string.Empty;

    [Indexed]
    public string Barcode { get; set; } = string.Empty;

    [Indexed]
    public string QrCode { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;
    public string ImagePath { get; set; } = string.Empty;
    public string IconGlyph { get; set; } = "📦";
    public int StockQuantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal SellingPrice { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}