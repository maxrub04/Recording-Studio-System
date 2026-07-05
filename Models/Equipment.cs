using RecordingStudioSystem.Models.ENUMS;

namespace RecordingStudioSystem.Models;

public abstract class Equipment
{
    private static readonly Dictionary<string, Equipment> _extent = new();
    public static IReadOnlyCollection<Equipment> GetExtent() => _extent.Values.ToList().AsReadOnly();

    public static Equipment? Find(string serialNumber) =>
        _extent.TryGetValue(serialNumber.Trim().ToLower(), out var eq) ? eq : null;

    internal static void RestoreToExtent(Equipment equipment) =>
        _extent.TryAdd(equipment.SerialNumber, equipment);

    public int Id { get; private set; }
    public string Name { get; private set; } = null!;
    public string SerialNumber { get; private set; } = null!;
    public EquipmentStatus Status { get; private set; }
    public decimal Price { get; private set; }
    public DateTime PurchaseDate { get; private set; }

    // Composition with MaintenanceRecord (Lecture 06).
    private readonly List<MaintenanceRecord> _history = new();
    public IReadOnlyList<MaintenanceRecord> MaintenanceHistory => _history.AsReadOnly();

    // Class-level set of every record ever attached to *any* equipment — used by
    // AddMaintenanceRecord to reject sharing a record between two wholes (canon's
    // "no sharing of parts" rule for compositions).
    private static readonly HashSet<MaintenanceRecord> _allRecords = new();

    public Room? Room { get; private set; }

    private readonly List<StudioTechnician> _technicians = new();
    public IReadOnlyList<StudioTechnician> Technicians => _technicians.AsReadOnly();

    // EF Core materialization ctor.
    protected Equipment() { }

    protected Equipment(string name, string serialNumber, EquipmentStatus status, decimal price, DateTime purchaseDate)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Equipment name cannot be empty.");
        if (string.IsNullOrWhiteSpace(serialNumber))
            throw new ArgumentException("Serial number cannot be empty.");
        if (price < 0)
            throw new ArgumentException("Price cannot be negative.");
        if (purchaseDate > DateTime.Now)
            throw new ArgumentException("Purchase date cannot be in the future.");

        var key = serialNumber.Trim().ToLower();
        if (_extent.ContainsKey(key))
            throw new InvalidOperationException($"Equipment with serial number '{serialNumber}' already exists.");

        Name = name.Trim();
        SerialNumber = key;
        Status = status;
        Price = price;
        PurchaseDate = purchaseDate;

        _extent[key] = this;
    }

    public decimal MonthlyMaintenanceCost(int month, int year)
    {
        if (month < 1 || month > 12)
            throw new ArgumentException("Month must be between 1 and 12.");
        return _history
            .Where(r => r.Date.Month == month && r.Date.Year == year)
            .Sum(r => r.Cost);
    }

    public void UpdateStatus(EquipmentStatus newStatus) => Status = newStatus;

    // Called by MaintenanceRecord.Create to keep both sides of the composition consistent
    // and to enforce the no-sharing rule via _allRecords.
    internal void AddMaintenanceRecord(MaintenanceRecord record)
    {
        if (_history.Contains(record))
            return;
        if (_allRecords.Contains(record))
            throw new InvalidOperationException("This maintenance record already belongs to another equipment.");

        _history.Add(record);
        _allRecords.Add(record);
    }

    // Back-link helpers (Lecture 05): the public side of each association lives on the
    // class that "drives" it (Room.AddEquipment, StudioTechnician.AssignEquipment); these
    // internals just keep our side in sync without recursing back into the driver.
    internal void SetRoom(Room room) => Room = room;

    internal void DetachFromRoom()
    {
        if (Room != null)
        {
            Room.RemoveEquipmentInternal(this);
            Room = null;
        }
    }

    internal void AddTechnician(StudioTechnician technician)
    {
        if (!_technicians.Contains(technician))
            _technicians.Add(technician);
    }

    internal void RemoveTechnician(StudioTechnician technician) => _technicians.Remove(technician);

    public override string ToString() =>
        $"{GetType().Name}: {Name} (SN: {SerialNumber}), Status: {Status}, Price: {Price}";
}
