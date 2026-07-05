using RecordingStudioSystem.Models.ENUMS;

namespace RecordingStudioSystem.Models;

public class Session
{
    public static readonly TimeSpan MinDuration = TimeSpan.FromHours(1);
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(8);
    private static readonly TimeSpan MinAdvanceBooking = TimeSpan.FromHours(24);
    
    private static readonly List<Session> _extent = new();
    public static IReadOnlyList<Session> GetExtent() => _extent.AsReadOnly();

    internal static void RestoreToExtent(Session session)
    {
        if (!_extent.Contains(session)) _extent.Add(session);
    }
    
    public int Id { get; private set; }
    
    public Room? Room { get; private set; }
    
    public DateTime StartTime { get; private set; }
    public DateTime EndTime { get; private set; }
    public DateTime Datestamp { get; private set; }
    public PaymentStatus PaymentStatus { get; private set; }
    public string? Description { get; private set; }
    public SessionStatus SessionStatus { get; private set; }
    public decimal? CancellationFee { get; private set; }
    
    private readonly List<Artist> _artists = new();
    public IReadOnlyList<Artist> Artists => _artists.AsReadOnly();
    
    private readonly List<Employee> _employees = new();
    public IReadOnlyList<Employee> Employees => _employees.AsReadOnly();

    public Review? Review { get; private set; }
    
    public Manager? Manager { get; private set; }
    
    private Session() { }

    private Session(
        DateTime startTime,
        DateTime endTime,
        string? description,
        PaymentStatus paymentStatus)
    {
        ValidateTimeRules(startTime, endTime);

        if (startTime < DateTime.Now.Add(MinAdvanceBooking))
            throw new ArgumentException("Session must be booked at least 24 hours in advance.");

        StartTime = startTime;
        EndTime = endTime;
        Datestamp = DateTime.Now;
        Description = description?.Trim();
        PaymentStatus = paymentStatus;
        SessionStatus = SessionStatus.Pending;

        _extent.Add(this);
    }

    public static Session Create(
        DateTime startTime,
        DateTime endTime,
        string? description = null,
        PaymentStatus paymentStatus = PaymentStatus.Unpaid)
        => new Session(startTime, endTime, description, paymentStatus);


    public bool ValidateTimeRules() => ValidateTimeRulesInternal(StartTime, EndTime);
    
    private static void ValidateTimeRules(DateTime startTime, DateTime endTime)
    {
        if (startTime >= endTime)
            throw new ArgumentException("StartTime must be before EndTime.");

        var duration = endTime - startTime;
        if (duration < MinDuration)
            throw new ArgumentException($"Session duration must be at least {MinDuration.TotalHours}h.");
        if (duration > MaxDuration)
            throw new ArgumentException($"Session duration cannot exceed {MaxDuration.TotalHours}h.");
        if (startTime.Date != endTime.Date)
            throw new ArgumentException("Session must start and end on the same day.");
    }

    private static bool ValidateTimeRulesInternal(DateTime startTime, DateTime endTime)
    {
        try { ValidateTimeRules(startTime, endTime); return true; }
        catch { return false; }
    }
    
    public bool ValidateAvailability(Room room) => IsRoomAvailable(room, StartTime, EndTime, this);

    public static bool IsRoomAvailable(Room room, DateTime startTime, DateTime endTime)
        => IsRoomAvailable(room, startTime, endTime, null);

    private static bool IsRoomAvailable(Room room, DateTime startTime, DateTime endTime, Session? ignore)
    {
        var activeStatuses = new[] { SessionStatus.Pending, SessionStatus.Confirmed, SessionStatus.Postponed };

        // Interval overlap: [a,b) and [c,d) intersect iff a < d AND b > c.
        // Same check lives in the PostgreSQL GiST exclusion constraint (tstzrange WITH &&)
        // as a fallback for concurrent inserts that race past this.
        return !_extent
            .Where(s => s != ignore
                && s.Room == room
                && activeStatuses.Contains(s.SessionStatus))
            .Any(s => s.StartTime < endTime && s.EndTime > startTime);
    }
    
    public int GetDurationMinutes() => (int)(EndTime - StartTime).TotalMinutes;

    public decimal CalculateCost(decimal hourlyRate)
    {
        var hours = (decimal)(EndTime - StartTime).TotalHours;
        return Math.Round(hours * hourlyRate, 2);
    }
    

    // Session lifecycle:
    //   Pending -> Confirmed -> Completed
    //           -> Postponed -> Pending  (after Reassign)
    //           -> Cancelled  (terminal)
    // Methods below check the expected predecessor and throw if the status is wrong.
    public void Confirm()
    {
        if (SessionStatus != SessionStatus.Pending)
            throw new InvalidOperationException("Only pending sessions can be confirmed.");
        SessionStatus = SessionStatus.Confirmed;
    }

    public void Complete()
    {
        if (SessionStatus != SessionStatus.Confirmed)
            throw new InvalidOperationException("Only confirmed sessions can be completed.");
        SessionStatus = SessionStatus.Completed;
    }

    public void Postpone(DateTime newStartTime, DateTime newEndTime)
    {
        if (SessionStatus != SessionStatus.Pending && SessionStatus != SessionStatus.Confirmed)
            throw new InvalidOperationException("Only pending or confirmed sessions can be postponed.");
        ValidateTimeRules(newStartTime, newEndTime);
        StartTime = newStartTime;
        EndTime = newEndTime;
        SessionStatus = SessionStatus.Postponed;
    }

    public void ReassignSlot(Room newRoom)
    {
        if (SessionStatus != SessionStatus.Postponed)
            throw new InvalidOperationException("Only postponed sessions can be reassigned.");
        if (newRoom == null)
            throw new ArgumentException("A room must be provided.");
        if (!IsRoomAvailable(newRoom, StartTime, EndTime, this))
            throw new InvalidOperationException("The new room is already booked for this time slot.");

        newRoom.AddSession(this); // sets Room + detaches from previous room
        SessionStatus = SessionStatus.Pending;
    }

    public void Cancel(decimal? cancellationFee = null)
    {
        if (SessionStatus == SessionStatus.Cancelled || SessionStatus == SessionStatus.Completed)
            throw new InvalidOperationException("Session is already cancelled or completed.");
        if (cancellationFee is < 0)
            throw new ArgumentException("Cancellation fee cannot be negative.");


        var wasConfirmed = SessionStatus == SessionStatus.Confirmed;

        SessionStatus = SessionStatus.Cancelled;
        CancellationFee = wasConfirmed ? cancellationFee : null;

        if (PaymentStatus == PaymentStatus.Paid)
            PaymentStatus = PaymentStatus.Refund;
    }

    public void RecordPayment()
    {
        if (SessionStatus != SessionStatus.Confirmed)
            throw new InvalidOperationException("Only confirmed sessions can be paid.");
        if (PaymentStatus != PaymentStatus.Unpaid)
            throw new InvalidOperationException("This session is not awaiting payment.");
        PaymentStatus = PaymentStatus.Paid;
    }
    

    internal void AddArtist(Artist artist)
    {
        if (!_artists.Contains(artist))
            _artists.Add(artist);
    }

    internal void RemoveArtist(Artist artist) => _artists.Remove(artist);

    internal void AddEmployee(Employee employee)
    {
        if (!_employees.Contains(employee))
            _employees.Add(employee);
    }

    internal void RemoveEmployee(Employee employee) => _employees.Remove(employee);

    internal void SetRoom(Room room)
    {
        if (Room != null && Room != room)
            Room.RemoveSessionInternal(this);
        Room = room;
    }


    internal void SetManager(Manager manager)
    {
        if (Manager != null && Manager != manager)
            throw new InvalidOperationException("This session is already overseen by another manager.");
        Manager = manager;
    }

    public void AttachReview(Review review)
    {
        if (SessionStatus != SessionStatus.Completed)
            throw new InvalidOperationException("Reviews can only be attached to completed sessions.");
        if (Review != null)
            throw new InvalidOperationException("Session already has a review.");
        Review = review;
    }
    
    public override string ToString() =>
        $"Session [{Id}]: {StartTime:g} — {EndTime:g}, Status: {SessionStatus}, Duration: {GetDurationMinutes()} min, Payment: {PaymentStatus}";
}
