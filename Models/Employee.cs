using RecordingStudioSystem.Models.ENUMS;

namespace RecordingStudioSystem.Models;

public abstract class Employee : User
{
    private static readonly Dictionary<string, Employee> _employeeExtent = new();

    public static IReadOnlyCollection<Employee> GetExtent() =>
        _employeeExtent.Values.ToList().AsReadOnly();

    public static Employee? Find(string email) =>
        _employeeExtent.TryGetValue(email.Trim().ToLower(), out var emp) ? emp : null;

    internal static void RestoreToExtent(Employee employee)
    {
        _employeeExtent.TryAdd(employee.Email, employee);
        User.RestoreToExtent(employee);
    }
    
    public DateTime HireDate { get; private set; }
    public decimal HourlyRate { get; private set; }
    public EmployeeStatus EmployeeStatus { get; private set; }

    // EF Core materialization ctor.
    protected Employee() { }

    protected Employee(
        DateTime hireDate,
        decimal hourlyRate,
        EmployeeStatus employeeStatus,
        string firstName,
        string lastName,
        string? middleName,
        string email,
        string phone,
        string password) : base(firstName, lastName, middleName, email, phone, password)
    {
        if (hireDate > DateTime.Now)
            throw new ArgumentException("Hire date cannot be in the future.");
        if (hourlyRate <= 0)
            throw new ArgumentException("Hourly rate must be greater than zero.");

        HireDate = hireDate;
        HourlyRate = hourlyRate;
        EmployeeStatus = employeeStatus;

        _employeeExtent[Email] = this;
    }
    
    private readonly List<Session> _sessions = new();
    public IReadOnlyList<Session> Sessions => _sessions.AsReadOnly();

    public void AddSession(Session session)
    {
        if (!_sessions.Contains(session))
        {
            _sessions.Add(session);
            session.AddEmployee(this);
        }
    }

    public void RemoveSession(Session session)
    {
        if (_sessions.Remove(session))
            session.RemoveEmployee(this);
    }

    public void UpdateHourlyRate(decimal newRate)
    {
        if (newRate <= 0)
            throw new ArgumentException("Hourly rate must be greater than zero.");
        // Lecture 08 dynamic constraint: salary cannot drop by more than 20% in one change.
        if (newRate < HourlyRate * 0.8m)
            throw new ArgumentException("Hourly rate cannot be decreased by more than 20%.");
        HourlyRate = newRate;
    }

    public void UpdateEmployeeStatus(EmployeeStatus newStatus) => EmployeeStatus = newStatus;
    
    public override string ToString() =>
        $"{base.ToString()}, HireDate: {HireDate:d}, Rate: {HourlyRate}/h, Status: {EmployeeStatus}";
}
