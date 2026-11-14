using SQLite;
namespace AdvancedShoppingApp.Models;

[Table("StoreExpenses")]
public sealed class StoreExpense
{
    [PrimaryKey,AutoIncrement] public int Id { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; } = "";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
[Table("StoreReminders")]
public sealed class StoreReminder
{
    [PrimaryKey,AutoIncrement] public int Id { get; set; }
    public string Description { get; set; } = "";
    public DateTime DueUtc { get; set; } = DateTime.UtcNow;
    public bool IsCompleted { get; set; }
}
