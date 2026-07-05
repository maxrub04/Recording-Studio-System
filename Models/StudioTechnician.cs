using RecordingStudioSystem.Models.ENUMS;

namespace RecordingStudioSystem.Models;

public class StudioTechnician : Employee
{
    private static readonly Dictionary<string, StudioTechnician> _technicianExtent = new();

    public static IReadOnlyCollection<StudioTechnician> GetExtent() =>
        _technicianExtent.Values.ToList().AsReadOnly();

    public static StudioTechnician? Find(string email) =>
        _technicianExtent.TryGetValue(email.Trim().ToLower(), out var tech) ? tech : null;

    internal static void RestoreToExtent(StudioTechnician technician)
    {
        _technicianExtent.TryAdd(technician.Email, technician);
        Employee.RestoreToExtent(technician);
    }

    private readonly List<Certification> _certifications = new();
    public IReadOnlyList<Certification> Certifications => _certifications.AsReadOnly();

    private readonly List<Equipment> _equipment = new();
    public IReadOnlyList<Equipment> AssignedEquipment => _equipment.AsReadOnly();

    private readonly List<Room> _rooms = new();
    public IReadOnlyList<Room> Rooms => _rooms.AsReadOnly();
    
    private StudioTechnician() { }

    private StudioTechnician(
        List<Certification> certifications,
        DateTime hireDate,
        decimal hourlyRate,
        EmployeeStatus employeeStatus,
        string firstName,
        string lastName,
        string? middleName,
        string email,
        string phone,
        string password) : base(hireDate, hourlyRate, employeeStatus, firstName, lastName, middleName, email, phone, password)
    {
        if (certifications == null || certifications.Count == 0)
            throw new ArgumentException("A technician must hold at least one certification.");

        _certifications.AddRange(certifications);

        _technicianExtent[Email] = this;
    }

    public static StudioTechnician Create(
        List<Certification> certifications,
        DateTime hireDate,
        decimal hourlyRate,
        EmployeeStatus employeeStatus,
        string firstName,
        string lastName,
        string? middleName,
        string email,
        string phone,
        string password)
        => new StudioTechnician(certifications, hireDate, hourlyRate, employeeStatus,
                                firstName, lastName, middleName, email, phone, password);

    public void ReportEquipmentStatus(Equipment equipment, EquipmentStatus status)
    {
        if (equipment == null)
            throw new ArgumentException("Equipment cannot be null.");
        equipment.UpdateStatus(status);
    }

    public void RequestEquipmentReplacement(Equipment equipment, string reason)
    {
        if (equipment == null)
            throw new ArgumentException("Equipment cannot be null.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Reason cannot be empty.");
        
        MaintenanceRecord.Create(equipment, DateTime.Now, 0m, $"Replacement requested: {reason}");
    }

    public void LendEquipment(Equipment equipment, Session session)
    {
        if (equipment == null)
            throw new ArgumentException("Equipment cannot be null.");
        if (session == null)
            throw new ArgumentException("Session cannot be null.");
        if (equipment.Status != EquipmentStatus.InStock)
            throw new InvalidOperationException("Only equipment that is in stock can be lent out.");
        
        if (equipment.Room == null || equipment.Room != session.Room)
            throw new InvalidOperationException("Equipment can only be lent for a session held in its room.");

        equipment.UpdateStatus(EquipmentStatus.InUse);
    }

    public void AssignEquipment(Equipment equipment)
    {
        if (!_equipment.Contains(equipment))
        {
            _equipment.Add(equipment);
            equipment.AddTechnician(this);
        }
    }

    public void UnassignEquipment(Equipment equipment)
    {
        if (_equipment.Remove(equipment))
            equipment.RemoveTechnician(this);
    }

    public void AssignRoom(Room room)
    {
        if (!_rooms.Contains(room))
        {
            _rooms.Add(room);
            room.AddTechnician(this);
        }
    }

    public void UnassignRoom(Room room)
    {
        if (_rooms.Remove(room))
            room.RemoveTechnician(this);
    }

    public override string ToString() =>
        $"{base.ToString()}, Certifications: {_certifications.Count}, Equipment: {_equipment.Count}";
}
