using SQLite;

namespace AdvancedShoppingApp.Models;

[Table("Sales")]
public class Sale
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public string InvoiceNumber { get; set; } = string.Empty;

    public DateTime SoldAtUtc { get; set; } = DateTime.UtcNow;

    [Ignore]
    public DateTime SoldAtLocal => SoldAtUtc.ToLocalTime();
    public decimal TotalAmount { get; set; }
    public decimal TotalCost { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public int? CustomerId { get; set; }
    public string OrderType { get; set; } = "InStore";
    public string PaymentMethod { get; set; } = "Cash";

    [Ignore]
    public string OrderTypeTitle => OrderType switch
    {
        "Takeaway" => "بیرون‌بر",
        "Delivery" => "ارسال",
        _ => "حضوری"
    };
    [Ignore]
    public string PaymentMethodTitle => PaymentMethod switch
    {
        "POS" => "کارت‌خوان (پوز)",
        "Credit" => "نسیه",
        _ => "نقدی"
    };
}

[Table("SaleItems")]
public class SaleItem
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int SaleId { get; set; }

    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitCostAtSale { get; set; }
    public decimal UnitPriceAtSale { get; set; }
    public decimal LineDiscount { get; set; }

    [Ignore]
    public decimal LineTotal => (UnitPriceAtSale * Quantity) - LineDiscount;

    [Ignore]
    public decimal GrossProfit => LineTotal - (UnitCostAtSale * Quantity);
}