using RecordingStudioSystem.Models.ENUMS;

namespace RecordingStudioSystem.Models;

public class Artist : User
{
    private static readonly Dictionary<string, Artist> _artistExtent = new();

    public static IReadOnlyCollection<Artist> GetExtent() =>
        _artistExtent.Values.ToList().AsReadOnly();

    public static Artist? Find(string email) =>
        _artistExtent.TryGetValue(email.Trim().ToLower(), out var artist) ? artist : null;

    internal static void RestoreToExtent(Artist artist)
    {
        _artistExtent.TryAdd(artist.Email, artist);
        User.RestoreToExtent(artist);
    }

    public DateTime JoinDate { get; private set; }
    public ArtistStatus ArtistStatus { get; private set; }
    public ArtistType ArtistType { get; private set; }
    public string StageName { get; private set; } = null!;
    
    private readonly List<Session> _sessions = new();
    public IReadOnlyList<Session> Sessions => _sessions.AsReadOnly();
    
    private readonly List<Review> _reviews = new();
    public IReadOnlyList<Review> Reviews => _reviews.AsReadOnly();

    // EF Core materialization ctor.
    private Artist() { }

    private Artist(
        DateTime joinDate,
        ArtistStatus artistStatus,
        ArtistType artistType,
        string stageName,
        string firstName,
        string lastName,
        string? middleName,
        string email,
        string phone,
        string password) : base(firstName, lastName, middleName, email, phone, password)
    {
        if (joinDate > DateTime.Now)
            throw new ArgumentException("Join date cannot be in the future.");
        if (string.IsNullOrWhiteSpace(stageName))
            throw new ArgumentException("Stage name cannot be empty.");

        JoinDate = joinDate;
        ArtistStatus = artistStatus;
        ArtistType = artistType;
        StageName = stageName.Trim();

        _artistExtent[Email] = this;
    }

    public static Artist Create(
        DateTime joinDate,
        ArtistStatus artistStatus,
        ArtistType artistType,
        string stageName,
        string firstName,
        string lastName,
        string? middleName,
        string email,
        string phone,
        string password)
        => new Artist(joinDate, artistStatus, artistType, stageName,
                      firstName, lastName, middleName, email, phone, password);

    public void UpdateArtistStatus(ArtistStatus newStatus) => ArtistStatus = newStatus;

    public void UpdateArtistType(ArtistType newType) => ArtistType = newType;

    public void UpdateStageName(string newStageName)
    {
        if (string.IsNullOrWhiteSpace(newStageName))
            throw new ArgumentException("Stage name cannot be empty.");
        StageName = newStageName.Trim();
    }
    
    public Session BookSession(Room room, DateTime startTime, DateTime endTime, string? description = null)
    {
        if (ArtistStatus != ArtistStatus.Active)
            throw new InvalidOperationException("Only active artists can book sessions.");
        if (room == null)
            throw new ArgumentException("A room must be selected.");

        // Use case step 11: validate operating hours BEFORE Session.Create, otherwise
        // a failed booking would leave an orphan Pending entry in Session._extent.
        var studio = room.Studio;
        if (TimeOnly.FromDateTime(startTime) < studio.OpenTime ||
            TimeOnly.FromDateTime(endTime) > studio.CloseTime)
            throw new InvalidOperationException("Session must fall within the studio's operating hours.");

        if (!Session.IsRoomAvailable(room, startTime, endTime))
            throw new InvalidOperationException("The room is already booked for this time slot.");

        // Session.Create handles duration / same-day / 24h lead-time validation internally.
        var session = Session.Create(startTime, endTime, description);
        room.AddSession(session);
        session.AddArtist(this);
        _sessions.Add(session);
        return session;
    }

    public void CancelSession(Session session, decimal? cancellationFee = null)
    {
        if (!_sessions.Contains(session))
            throw new InvalidOperationException("This session does not belong to the artist.");
        session.Cancel(cancellationFee);
    }

    public Review GiveReview(Session session, int rating, string? comment = null)
    {
        if (!_sessions.Contains(session))
            throw new InvalidOperationException("Artist can only review their own sessions.");
        if (session.SessionStatus != SessionStatus.Completed)
            throw new InvalidOperationException("Can only review completed sessions.");

        var review = Review.Create(rating, comment, this, session);
        review.Submit();
        _reviews.Add(review);
        return review;
    }
    
    public override string ToString() =>
        $"Artist: {StageName} ({FirstName} {LastName}), Type: {ArtistType}, Status: {ArtistStatus}, Joined: {JoinDate:d}";
}
