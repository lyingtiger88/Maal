using AdvancedShoppingApp.Services;
namespace AdvancedShoppingApp.Models;

public sealed class CartLine
{
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public string ImageFileName { get; set; } = string.Empty;
    public bool HasImage => !string.IsNullOrWhiteSpace(ImageFileName) &&
        File.Exists(Path.Combine(FileSystem.AppDataDirectory, "ProductImages", Path.GetFileName(ImageFileName)));
    public string ImageSourcePath => HasImage
        ? Path.Combine(FileSystem.AppDataDirectory, "ProductImages", Path.GetFileName(ImageFileName))
        : string.Empty;
    public decimal Total => Quantity * UnitPrice;
    public string Description => $"{Name} × {Quantity} = {Money.Format(Total)}";
}
