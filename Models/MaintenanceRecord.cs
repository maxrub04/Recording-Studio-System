namespace RecordingStudioSystem.Models;

public class MaintenanceRecord
{
    private static readonly List<MaintenanceRecord> _extent = new();
    public static IReadOnlyList<MaintenanceRecord> GetExtent() => _extent.AsReadOnly();

    internal static void RestoreToExtent(MaintenanceRecord record)
    {
        if (!_extent.Contains(record)) _extent.Add(record);
    }

    public int Id { get; private set; }
    public DateTime Date { get; private set; }
    public decimal Cost { get; private set; }
    public string Description { get; private set; } = null!;

    public Equipment Equipment { get; private set; } = null!;

    // EF Core materialization ctor.
    private MaintenanceRecord() { }

    private MaintenanceRecord(Equipment equipment, DateTime date, decimal cost, string description)
    {
        if (cost < 0)
            throw new ArgumentException("Cost cannot be negative.");
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Description cannot be empty.");

        Equipment = equipment;
        Date = date;
        Cost = cost;
        Description = description.Trim();

        _extent.Add(this);
    }

    // Composition factory (Lecture 06): a part cannot exist without its whole,
    // so we take Equipment, validate, build, and add the reverse link atomically.
    public static MaintenanceRecord Create(Equipment equipment, DateTime date, decimal cost, string description)
    {
        if (equipment == null)
            throw new ArgumentException("A maintenance record must belong to an equipment.");

        var record = new MaintenanceRecord(equipment, date, cost, description);
        equipment.AddMaintenanceRecord(record);
        return record;
    }

    public override string ToString() =>
        $"Maintenance [{Date:d}]: {Description}, Cost: {Cost} ({Equipment.Name})";
}
