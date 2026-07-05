namespace RecordingStudioSystem.Models;

public class Review
{
    public const int MinRating = 1;
    public const int MaxRating = 5;
    
    private static readonly List<Review> _extent = new();
    public static IReadOnlyList<Review> GetExtent() => _extent.AsReadOnly();

    internal static void RestoreToExtent(Review review)
    {
        if (!_extent.Contains(review)) _extent.Add(review);
    }
    
    public int Id { get; private set; }
    
    public int Rating { get; private set; }
    public string? Comment { get; private set; }
    public DateTime CreationDate { get; private set; }
    public bool IsSubmitted { get; private set; }
    
    public Artist Artist { get; private set; } = null!;
    
    public Session? Session { get; private set; }
    
    private Review() { }

    private Review(int rating, string? comment, Artist artist, Session? session)
    {
        if (rating < MinRating || rating > MaxRating)
            throw new ArgumentException($"Rating must be between {MinRating} and {MaxRating}.");

        Rating = rating;
        Comment = comment?.Trim();
        CreationDate = DateTime.Now;
        IsSubmitted = false;
        Artist = artist;
        Session = session;

        _extent.Add(this);
    }
    
    public static Review Create(int rating, string? comment, Artist artist, Session? session = null)
    {
        var review = new Review(rating, comment, artist, session);

        if (session != null)
            session.AttachReview(review);

        return review;
    }
    
    public void Submit()
    {
        if (IsSubmitted)
            throw new InvalidOperationException("Review has already been submitted.");
        IsSubmitted = true;
    }
    
    public void Edit(int rating, string? comment)
    {
        if (rating < MinRating || rating > MaxRating)
            throw new ArgumentException($"Rating must be between {MinRating} and {MaxRating}.");

        Rating = rating;
        Comment = comment?.Trim();
    }
    
    public override string ToString() =>
        $"Review by {Artist.StageName}: {Rating}/{MaxRating} — {Comment ?? "(no comment)"} [{(IsSubmitted ? "Submitted" : "Draft")}]";
}
