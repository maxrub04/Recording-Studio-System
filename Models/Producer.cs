using RecordingStudioSystem.Models.ENUMS;

namespace RecordingStudioSystem.Models;

public class Producer : Employee
{
    private static readonly Dictionary<string, Producer> _producerExtent = new();

    public static IReadOnlyCollection<Producer> GetExtent() =>
        _producerExtent.Values.ToList().AsReadOnly();

    public static Producer? Find(string email) =>
        _producerExtent.TryGetValue(email.Trim().ToLower(), out var prod) ? prod : null;

    internal static void RestoreToExtent(Producer producer)
    {
        _producerExtent.TryAdd(producer.Email, producer);
        Employee.RestoreToExtent(producer);
    }

    public decimal RoyaltyRate { get; private set; }

    private readonly List<Genre> _genres = new();
    public IReadOnlyList<Genre> Genres => _genres.AsReadOnly();
    
    private Producer() { }

    private Producer(
        List<Genre> genres,
        decimal royaltyRate,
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
        if (royaltyRate < 0 || royaltyRate > 100)
            throw new ArgumentException("Royalty rate must be between 0 and 100.");
        if (genres == null || genres.Count == 0)
            throw new ArgumentException("A producer must work with at least one genre.");

        RoyaltyRate = royaltyRate;
        _genres.AddRange(genres);

        _producerExtent[Email] = this;
    }

    public static Producer Create(
        List<Genre> genres,
        decimal royaltyRate,
        DateTime hireDate,
        decimal hourlyRate,
        EmployeeStatus employeeStatus,
        string firstName,
        string lastName,
        string? middleName,
        string email,
        string phone,
        string password)
        => new Producer(genres, royaltyRate, hireDate, hourlyRate, employeeStatus,
                        firstName, lastName, middleName, email, phone, password);

    // Spec-required method on Producer. Returns a snapshot of the inherited
    // Employee.Sessions association — producers are assigned to sessions by a Manager.
    public List<Session> ViewAssignedSessions() => Sessions.ToList();

    public override string ToString() =>
        $"{base.ToString()}, Royalty: {RoyaltyRate}, Genres: {_genres.Count}";
}
