using SQLite;

namespace AdvancedShoppingApp.Models;

[Table("CustomerQueue")]
public sealed class CustomerQueueEntry
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int CustomerId { get; set; }

    [Indexed]
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    // Waiting or InProgress. Completed entries are removed after checkout.
    public string Status { get; set; } = "Waiting";

    [Ignore]
    public string CustomerName { get; set; } = string.Empty;

    [Ignore]
    public string QueueNumber => Id.ToString()
        .Replace("0", "۰").Replace("1", "۱").Replace("2", "۲")
        .Replace("3", "۳").Replace("4", "۴").Replace("5", "۵")
        .Replace("6", "۶").Replace("7", "۷").Replace("8", "۸").Replace("9", "۹");

    [Ignore]
    public bool IsInProgress => Status == "InProgress";
}
