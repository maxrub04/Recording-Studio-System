using RecordingStudioSystem.Models.ENUMS;

namespace RecordingStudioSystem.Models;

public class Room
{
    private static readonly SessionStatus[] ActiveStatuses =
        { SessionStatus.Pending, SessionStatus.Confirmed, SessionStatus.Postponed };
    
    private static readonly List<Room> _extent = new();
    public static IReadOnlyList<Room> GetExtent() => _extent.AsReadOnly();

    internal static void RestoreToExtent(Room room)
    {
        if (!_extent.Contains(room)) _extent.Add(room);
    }

    public int Id { get; private set; }
    public int Number { get; private set; }
    public RoomType Type { get; private set; }
    public int Capacity { get; private set; }
    public decimal HourlyRate { get; private set; }
    public string? Description { get; private set; }

    public Studio Studio { get; private set; } = null!;

    private readonly List<Session> _sessions = new();
    public IReadOnlyList<Session> Sessions => _sessions.AsReadOnly();

    private readonly List<Equipment> _equipment = new();
    public IReadOnlyList<Equipment> Equipment => _equipment.AsReadOnly();

    private readonly List<StudioTechnician> _technicians = new();
    public IReadOnlyList<StudioTechnician> Technicians => _technicians.AsReadOnly();
    
    private Room() { }

    private Room(Studio studio, int number, RoomType type, int capacity, decimal hourlyRate, string? description)
    {
        if (number <= 0)
            throw new ArgumentException("Room number must be greater than zero.");
        if (capacity <= 0)
            throw new ArgumentException("Capacity must be greater than zero.");
        if (hourlyRate < 0)
            throw new ArgumentException("Hourly rate cannot be negative.");

        Studio = studio;
        Number = number;
        Type = type;
        Capacity = capacity;
        HourlyRate = hourlyRate;
        Description = description?.Trim();

        _extent.Add(this);
    }
    
    public static Room Create(Studio studio, int number, RoomType type, int capacity, decimal hourlyRate, string? description = null)
    {
        if (studio == null)
            throw new ArgumentException("A room must belong to a studio.");

        var room = new Room(studio, number, type, capacity, hourlyRate, description);
        studio.AddRoom(room);
        return room;
    }

    public bool GetAvailability(DateTime startTime, DateTime endTime)
    {
        return !_sessions
            .Where(s => ActiveStatuses.Contains(s.SessionStatus))
            .Any(s => s.StartTime < endTime && s.EndTime > startTime);
    }

    public void AddSession(Session session)
    {
        if (_sessions.Contains(session))
            return;
        _sessions.Add(session);
        session.SetRoom(this);
    }

    internal void RemoveSessionInternal(Session session) => _sessions.Remove(session);

    public void AddEquipment(Equipment equipment)
    {
        if (_equipment.Contains(equipment))
            return;

        equipment.DetachFromRoom();
        _equipment.Add(equipment);
        equipment.SetRoom(this);
    }

    internal void RemoveEquipmentInternal(Equipment equipment) => _equipment.Remove(equipment);

    internal void AddTechnician(StudioTechnician technician)
    {
        if (!_technicians.Contains(technician))
            _technicians.Add(technician);
    }

    internal void RemoveTechnician(StudioTechnician technician) => _technicians.Remove(technician);

    public override string ToString() =>
        $"Room #{Number} ({Type}), Capacity: {Capacity}, Rate: {HourlyRate}/h, Studio: {Studio.Name}";
}
