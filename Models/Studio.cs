namespace RecordingStudioSystem.Models;

public class Studio
{
    private static readonly Dictionary<string, Studio> _extent = new();
    public static IReadOnlyCollection<Studio> GetExtent() => _extent.Values.ToList().AsReadOnly();

    public static Studio? Find(string name) =>
        _extent.TryGetValue(name.Trim().ToLower(), out var studio) ? studio : null;

    internal static void RestoreToExtent(Studio studio) =>
        _extent.TryAdd(studio.Name.Trim().ToLower(), studio);

    public int Id { get; private set; }
    public string Name { get; private set; } = null!;
    public string Address { get; private set; } = null!;
    public string ContactEmail { get; private set; } = null!;
    public TimeOnly OpenTime { get; private set; }
    public TimeOnly CloseTime { get; private set; }
    
    private readonly List<Room> _rooms = new();
    public IReadOnlyList<Room> Rooms => _rooms.AsReadOnly();
    
    private static readonly HashSet<Room> _allRooms = new();
    
    private Studio() { }

    private Studio(string name, string address, string contactEmail, TimeOnly openTime, TimeOnly closeTime)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Studio name cannot be empty.");
        if (string.IsNullOrWhiteSpace(address))
            throw new ArgumentException("Address cannot be empty.");
        if (string.IsNullOrWhiteSpace(contactEmail))
            throw new ArgumentException("Contact email cannot be empty.");
        if (closeTime <= openTime)
            throw new ArgumentException("Close time must be after open time.");

        var key = name.Trim().ToLower();
        if (_extent.ContainsKey(key))
            throw new InvalidOperationException($"Studio with name '{name}' already exists.");

        Name = name.Trim();
        Address = address.Trim();
        ContactEmail = contactEmail.Trim().ToLower();
        OpenTime = openTime;
        CloseTime = closeTime;

        _extent[key] = this;
    }

    public static Studio Create(string name, string address, string contactEmail, TimeOnly openTime, TimeOnly closeTime)
        => new Studio(name, address, contactEmail, openTime, closeTime);

    public bool IsOpen(DateTime dateTime)
    {
        var t = TimeOnly.FromDateTime(dateTime);
        return t >= OpenTime && t < CloseTime;
    }

    public void UpdateOperatingHours(TimeOnly openTime, TimeOnly closeTime)
    {
        if (closeTime <= openTime)
            throw new ArgumentException("Close time must be after open time.");
        OpenTime = openTime;
        CloseTime = closeTime;
    }
    
    internal void AddRoom(Room room)
    {
        if (_rooms.Contains(room))
            return;
        if (_allRooms.Contains(room))
            throw new InvalidOperationException("This room already belongs to another studio.");

        _rooms.Add(room);
        _allRooms.Add(room);
    }

    public override string ToString() =>
        $"Studio: {Name}, {Address}, Hours: {OpenTime}-{CloseTime}, Rooms: {_rooms.Count}";
}
