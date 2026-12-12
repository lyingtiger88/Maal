using SQLite;
using System.ComponentModel;

namespace AdvancedShoppingApp.Models;

[Table("Products")]
public class Product : INotifyPropertyChanged
{
    private int _cartQuantity;

    public event PropertyChangedEventHandler? PropertyChanged;

    [Ignore]
    public int CartQuantity
    {
        get => _cartQuantity;
        set
        {
            if (_cartQuantity == value) return;
            _cartQuantity = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CartQuantity)));
        }
    }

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
    // Relative filename in the app's ProductImages directory; portable across devices and backups.
    public string ImageFileName { get; set; } = string.Empty;
    public string IconGlyph { get; set; } = "📦";

    [Ignore]
    public bool HasImage => !string.IsNullOrWhiteSpace(ImageFileName) &&
        File.Exists(Path.Combine(FileSystem.AppDataDirectory, "ProductImages", Path.GetFileName(ImageFileName)));

    [Ignore]
    public bool HasNoImage => !HasImage;

    [Ignore]
    public string ImageSourcePath => HasImage
        ? Path.Combine(FileSystem.AppDataDirectory, "ProductImages", Path.GetFileName(ImageFileName)) : string.Empty;
    public int StockQuantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal SellingPrice { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}