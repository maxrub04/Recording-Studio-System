using RecordingStudioSystem.Models.ENUMS;

namespace RecordingStudioSystem.Models;

public class Manager : Employee
{
    private static readonly Dictionary<string, Manager> _managerExtent = new();

    public static IReadOnlyCollection<Manager> GetExtent() =>
        _managerExtent.Values.ToList().AsReadOnly();

    public static Manager? Find(string email) =>
        _managerExtent.TryGetValue(email.Trim().ToLower(), out var mgr) ? mgr : null;

    internal static void RestoreToExtent(Manager manager)
    {
        _managerExtent.TryAdd(manager.Email, manager);
        Employee.RestoreToExtent(manager);
    }

    public string Department { get; private set; } = null!;
    
    private readonly List<Manager> _subordinates = new();
    public IReadOnlyList<Manager> Subordinates => _subordinates.AsReadOnly();

    private readonly List<Manager> _supervisors = new();
    public IReadOnlyList<Manager> Supervisors => _supervisors.AsReadOnly();

    private readonly List<Session> _managedSessions = new();
    public IReadOnlyList<Session> ManagedSessions => _managedSessions.AsReadOnly();
    
    private readonly List<User> _managedUsers = new();
    public IReadOnlyList<User> ManagedUsers => _managedUsers.AsReadOnly();
    
    private Manager() { }

    private Manager(
        string department,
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
        if (string.IsNullOrWhiteSpace(department))
            throw new ArgumentException("Department cannot be empty.");

        Department = department.Trim();
        _managerExtent[Email] = this;
    }

    public static Manager Create(
        string department,
        DateTime hireDate,
        decimal hourlyRate,
        EmployeeStatus employeeStatus,
        string firstName,
        string lastName,
        string? middleName,
        string email,
        string phone,
        string password)
        => new Manager(department, hireDate, hourlyRate, employeeStatus,
                       firstName, lastName, middleName, email, phone, password);

    public void AddSubordinate(Manager subordinate)
    {
        if (subordinate == this)
            throw new InvalidOperationException("Manager cannot supervise themselves.");
        if (!_subordinates.Contains(subordinate))
        {
            _subordinates.Add(subordinate);
            subordinate._supervisors.Add(this);
            // Writing directly to subordinate._supervisors to avoid recursion — a public
            //AddSupervisor() would call back into AddSubordinate() and loop forever.
        }
    }

    public void RemoveSubordinate(Manager subordinate)
    {
        if (_subordinates.Remove(subordinate))
            subordinate._supervisors.Remove(this);
    }

    public int GetManagedUsersCount() => _managedUsers.Count;
    
    
    public Session CreateSession(Artist artist, Room room, DateTime startTime, DateTime endTime, string? description = null)
    {
        if (artist == null) throw new ArgumentException("Artist cannot be null.");

        var session = artist.BookSession(room, startTime, endTime, description);
        OverseeSession(session);
        return session;
    }

    // Claim ownership of a session. session.SetManager throws if a different manager
    // already oversees it, enforcing the "at most one manager per session" invariant.
    public void OverseeSession(Session session)
    {
        if (_managedSessions.Contains(session))
            return;
        session.SetManager(this);
        _managedSessions.Add(session);
    }

    public void CancelSession(Session session, decimal? fee = null)
    {
        EnsureManaged(session);
        session.Cancel(fee);
    }

    public void ConfirmSession(Session session)
    {
        EnsureManaged(session);
        session.Confirm();
    }

    public void CompleteSession(Session session)
    {
        EnsureManaged(session);
        session.Complete();
    }

    public void PostponeSession(Session session, DateTime newStartTime, DateTime newEndTime)
    {
        EnsureManaged(session);
        session.Postpone(newStartTime, newEndTime);
    }

    public void AssignRoomToSession(Session session, Room room)
    {
        EnsureManaged(session);
        room.AddSession(session);
    }

    public void ReassignSlot(Session session, Room newRoom)
    {
        EnsureManaged(session);
        session.ReassignSlot(newRoom);
    }

    public void AssignEmployeeToSession(Session session, Employee employee)
    {
        EnsureManaged(session);
        if (employee == null) throw new ArgumentException("Employee cannot be null.");
        employee.AddSession(session);
    }

    public void RecordPayment(Session session)
    {
        EnsureManaged(session);
        session.RecordPayment();
    }


    public void AddManagedUser(User user)
    {
        if (_managedUsers.Contains(user))
            return;
        user.AssignManager(this);
        _managedUsers.Add(user);
    }

    public void RemoveManagedUser(User user)
    {
        if (_managedUsers.Remove(user))
            user.UnassignManager();
    }

    private void EnsureManaged(Session session)
    {
        if (session == null || !_managedSessions.Contains(session))
            throw new InvalidOperationException("This session is not managed by this manager.");
    }

    public override string ToString() =>
        $"{base.ToString()}, Department: {Department}, Subordinates: {_subordinates.Count}, ManagedSessions: {_managedSessions.Count}";
}
