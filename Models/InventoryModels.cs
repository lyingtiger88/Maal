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
