using SQLite;
using AdvancedShoppingApp.Services;
namespace AdvancedShoppingApp.Models;
[Table("Customers")]
public sealed class Customer
{
 [PrimaryKey, AutoIncrement] public int Id { get; set; }
 public string Name { get; set; } = "";
 public string Phone { get; set; } = "";
 public string Address { get; set; } = "";
 public string Notes { get; set; } = "";
}
[Table("CustomerLedger")]
public sealed class CustomerLedgerEntry
{
 [PrimaryKey, AutoIncrement] public int Id { get; set; }
 [Indexed] public int CustomerId { get; set; }
 public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
 public decimal Amount { get; set; } // Positive: debt, negative: payment
 public string Description { get; set; } = "";
 public int SaleId { get; set; }
 [Ignore] public string Display => $"{CreatedUtc.ToLocalTime():yyyy/MM/dd HH:mm} | {Description} | {Money.Format(Amount)}";
}
