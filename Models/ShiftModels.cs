using SQLite;

namespace AdvancedShoppingApp.Models;

[Table("ShiftDefinitions")]
public sealed class ShiftDefinition
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Unique]
    public string Name { get; set; } = string.Empty;

    // Stored as 24-hour HH:mm strings for portable SQLite persistence.
    public string StartTime { get; set; } = "08:00";
    public string EndTime { get; set; } = "16:00";

    // Hourly wage in the store's configured currency.
    public decimal HourlyWage { get; set; }

    public bool IsActive { get; set; } = true;
}

[Table("ShiftAttendance")]
public sealed class ShiftAttendance
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int ShiftDefinitionId { get; set; }

    // Snapshot fields preserve the historical record if a shift is later edited or deleted.
    public string ShiftName { get; set; } = string.Empty;
    public string PlannedStartTime { get; set; } = string.Empty;
    public string PlannedEndTime { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;

    [Indexed]
    public DateTime StartedAtLocal { get; set; } = DateTime.Now;

    public DateTime? EndedAtLocal { get; set; }
    public int WorkedMinutes { get; set; }
    public decimal HourlyWage { get; set; }
    public decimal WageAmount { get; set; }

    [Ignore]
    public bool IsOpen => !EndedAtLocal.HasValue;

    [Ignore]
    public string PickerLabel =>
        $"{EmployeeName} • {ShiftName} • شروع {StartedAtLocal:HH:mm}";
}
