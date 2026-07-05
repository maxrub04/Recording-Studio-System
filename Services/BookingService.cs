using Microsoft.EntityFrameworkCore;
using Npgsql;
using RecordingStudioSystem.Data;
using RecordingStudioSystem.Models;
using RecordingStudioSystem.Models.ENUMS;

namespace RecordingStudioSystem.Services;


public class ConcurrentBookingException : InvalidOperationException
{
    public ConcurrentBookingException(string message) : base(message) { }
}

public class BookingService
{
    private static readonly SessionStatus[] Active =
        { SessionStatus.Pending, SessionStatus.Confirmed, SessionStatus.Postponed };

    private readonly AppDbContext _db;
    public BookingService(AppDbContext db) => _db = db;

    public async Task<(TimeOnly Open, TimeOnly Close)?> GetOperatingHoursAsync()
    {
        var studio = await _db.Studios.FirstOrDefaultAsync();
        return studio is null ? null : (studio.OpenTime, studio.CloseTime);
    }

    public async Task<List<Room>> GetAvailableRoomsAsync(DateTime start, DateTime end)
    {
        return await _db.Rooms
            .Include(r => r.Studio)
            .Where(r => !_db.Sessions.Any(s =>
                s.Room!.Id == r.Id &&
                Active.Contains(s.SessionStatus) &&
                s.StartTime < end && s.EndTime > start))
            .ToListAsync();
    }


    //same-day alternative slots of the same duration
    public async Task<List<(DateTime Start, DateTime End, int FreeRooms)>> SuggestSlotsAsync(
        DateTime desiredStart, DateTime desiredEnd, int maxResults = 3)
    {
        var duration = desiredEnd - desiredStart;
        if (duration <= TimeSpan.Zero) return new();

        var hours = await GetOperatingHoursAsync();
        if (hours is null) return new();

        var date = desiredStart.Date;
        var open = date.Add(hours.Value.Open.ToTimeSpan());
        var close = date.Add(hours.Value.Close.ToTimeSpan());
        
        var minLead = DateTime.Now.AddHours(24);
        var earliest = open < minLead ? minLead : open;
        var latestStart = close - duration;
        if (earliest > latestStart) return new();

        var totalRooms = await _db.Rooms.CountAsync();
        var dayEnd = date.AddDays(1);

        var sessions = await _db.Sessions
            .AsNoTracking()
            .Where(s => Active.Contains(s.SessionStatus)
                        && s.StartTime < dayEnd && s.EndTime > date)
            .Select(s => new { RoomId = s.Room!.Id, s.StartTime, s.EndTime })
            .ToListAsync();

        var candidates = new List<(DateTime Start, DateTime End, int FreeRooms)>();
        for (var s = earliest; s <= latestStart; s = s.AddHours(1))
        {
            if (s == desiredStart) continue;
            var e = s + duration;
            var occupied = sessions
                .Where(x => x.StartTime < e && x.EndTime > s)
                .Select(x => x.RoomId)
                .Distinct()
                .Count();
            var free = totalRooms - occupied;
            if (free > 0)
                candidates.Add((s, e, free));
        }

        return candidates
            .OrderBy(x => Math.Abs((x.Start - desiredStart).TotalMinutes))
            .Take(maxResults)
            .ToList();
    }


    public async Task<List<Session>> GetMyBookingsAsync(int artistId)
    {
        return await _db.Sessions
            .AsNoTracking()
            .Include(s => s.Room!).ThenInclude(r => r.Studio)
            .Include(s => s.Review)
            .Where(s => s.Artists.Any(a => a.Id == artistId))
            .OrderByDescending(s => s.StartTime)
            .ToListAsync();
    }

    public async Task<Review> GiveReviewAsync(int artistId, int sessionId, int rating, string? comment)
    {

        var artist = await _db.Users.OfType<Artist>()
            .Include(a => a.Sessions).ThenInclude(s => s.Review)
            .Include(a => a.Reviews)
            .FirstOrDefaultAsync(a => a.Id == artistId)
            ?? throw new InvalidOperationException("Artist not found.");

        var session = artist.Sessions.FirstOrDefault(s => s.Id == sessionId)
            ?? throw new InvalidOperationException("Session not found in your bookings.");

        var review = artist.GiveReview(session, rating, comment);
        _db.Add(review);
        await _db.SaveChangesAsync();
        return review;
    }

    public async Task CancelMyBookingAsync(int artistId, int sessionId)
    {
        var session = await _db.Sessions
            .Include(s => s.Artists)
            .FirstOrDefaultAsync(s => s.Id == sessionId)
            ?? throw new InvalidOperationException("Session not found.");

        if (!session.Artists.Any(a => a.Id == artistId))
            throw new InvalidOperationException("This session does not belong to you.");
        
        session.Cancel(null);
        await _db.SaveChangesAsync();
    }

    public async Task<Session> BookAsync(int artistId, int roomId, DateTime start, DateTime end, string? description)
    {

        var artist = await _db.Users.OfType<Artist>().FirstOrDefaultAsync(a => a.Id == artistId)
            ?? throw new InvalidOperationException("Artist not found.");
        var room = await _db.Rooms.Include(r => r.Studio).FirstOrDefaultAsync(r => r.Id == roomId)
            ?? throw new InvalidOperationException("Room not found.");
        
        var session = artist.BookSession(room, start, end, description);

        _db.Add(session);
        try
        {
            await _db.SaveChangesAsync();
        }
        // Two concurrent requests can both pass the in-memory check (TOCTOU).
        // The DB exclusion constraint catches the loser with SQLSTATE 23P01.
        // Rethrown as ConcurrentBookingException so the UI can show something useful.
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23P01" })
        {

            throw new ConcurrentBookingException("Selected room was just booked by another user.");
        }

        return session;
    }
}
