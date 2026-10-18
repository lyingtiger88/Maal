using SQLite;

namespace AdvancedShoppingApp.Models;

public sealed class DebtorSummary
{
    [PrimaryKey]
    public string CustomerName { get; set; } = string.Empty;
    public int InvoiceCount { get; set; }
    public decimal TotalDebt { get; set; }
    public DateTime LastInvoiceAtUtc { get; set; }

    [Ignore]
    public DateTime LastInvoiceAtLocal => LastInvoiceAtUtc.ToLocalTime();
}