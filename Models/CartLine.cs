namespace AdvancedShoppingApp.Models;

public sealed class CartLine
{
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Total => Quantity * UnitPrice;
    public string Description => $"{Name}  × {Quantity}  = {Total:N0} تومان";
}
