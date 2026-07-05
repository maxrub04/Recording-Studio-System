using Microsoft.EntityFrameworkCore;
using Npgsql;
using RecordingStudioSystem.Data;
using RecordingStudioSystem.Models;
using RecordingStudioSystem.Models.ENUMS;

namespace RecordingStudioSystem.Services;

public class ManagerService
{
    private readonly AppDbContext _db;
    public ManagerService(AppDbContext db) => _db = db;
    
    public async Task<List<Session>> ListSessionsAsync()
    {
        return await _db.Sessions
            .AsNoTracking()
            .Include(s => s.Room!).ThenInclude(r => r.Studio)
            .Include(s => s.Artists)
            .Include(s => s.Employees)
            .Include(s => s.Manager)
            .OrderBy(s => s.StartTime)
            .ToListAsync();
    }

    public async Task ConfirmAsync(int managerId, int sessionId)
    {
        var (mgr, ses) = await LoadAndClaimAsync(managerId, sessionId);
        mgr.ConfirmSession(ses);
        await _db.SaveChangesAsync();
    }

    public async Task CompleteAsync(int managerId, int sessionId)
    {
        var (mgr, ses) = await LoadAndClaimAsync(managerId, sessionId);
        mgr.CompleteSession(ses);
        await _db.SaveChangesAsync();
    }

    public async Task CancelAsync(int managerId, int sessionId, decimal? fee = null)
    {
        var (mgr, ses) = await LoadAndClaimAsync(managerId, sessionId);
        mgr.CancelSession(ses, fee);
        await _db.SaveChangesAsync();
    }

    public async Task RecordPaymentAsync(int managerId, int sessionId)
    {
        var (mgr, ses) = await LoadAndClaimAsync(managerId, sessionId);
        mgr.RecordPayment(ses);
        await _db.SaveChangesAsync();
    }

    public async Task PostponeAsync(int managerId, int sessionId, DateTime newStart, DateTime newEnd)
    {
        var (mgr, ses) = await LoadAndClaimAsync(managerId, sessionId);
        mgr.PostponeSession(ses, newStart, newEnd);
        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23P01" })
        {

            throw new ConcurrentBookingException(
                "The current room is already booked at the new time. Pick a different time, or postpone and then Reassign to another room.");
        }
    }

    public async Task ReassignSlotAsync(int managerId, int sessionId, int newRoomId)
    {
        var (mgr, ses) = await LoadAndClaimAsync(managerId, sessionId);
        var room = await _db.Rooms.Include(r => r.Studio).FirstOrDefaultAsync(r => r.Id == newRoomId)
            ?? throw new InvalidOperationException("Room not found.");

        mgr.ReassignSlot(ses, room);
        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23P01" })
        {
            throw new ConcurrentBookingException("Selected room was just booked by another user.");
        }
    }

    public async Task AssignEmployeeAsync(int managerId, int sessionId, int employeeId)
    {
        var (mgr, ses) = await LoadAndClaimAsync(managerId, sessionId);

        var emp = await _db.Users.OfType<Employee>()
            .Include(e => e.Sessions)
            .FirstOrDefaultAsync(e => e.Id == employeeId)
            ?? throw new InvalidOperationException("Employee not found.");
        mgr.AssignEmployeeToSession(ses, emp);
        await _db.SaveChangesAsync();
    }


    public async Task<Session> CreateSessionAsync(
        int managerId, int artistId, int roomId,
        DateTime start, DateTime end, string? description, int? employeeId)
    {
        var mgr = await _db.Users.OfType<Manager>()
            .Include(m => m.ManagedSessions)
            .FirstOrDefaultAsync(m => m.Id == managerId)
            ?? throw new InvalidOperationException("Manager not found.");

        var artist = await _db.Users.OfType<Artist>()
            .Include(a => a.Sessions)
            .FirstOrDefaultAsync(a => a.Id == artistId)
            ?? throw new InvalidOperationException("Artist not found.");

        var room = await _db.Rooms.Include(r => r.Studio).FirstOrDefaultAsync(r => r.Id == roomId)
            ?? throw new InvalidOperationException("Room not found.");

        Employee? emp = null;
        if (employeeId.HasValue)
        {
            emp = await _db.Users.OfType<Employee>()
                .Include(e => e.Sessions)
                .FirstOrDefaultAsync(e => e.Id == employeeId.Value)
                ?? throw new InvalidOperationException("Employee not found.");
        }

        var session = mgr.CreateSession(artist, room, start, end, description);
        if (emp != null)
            mgr.AssignEmployeeToSession(session, emp);

        _db.Add(session);
        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23P01" })
        {
            throw new ConcurrentBookingException("Selected room was just booked by another user.");
        }
        return session;
    }

    public async Task<List<Employee>> ListEmployeesAsync() =>
        await _db.Users.OfType<Employee>().AsNoTracking().ToListAsync();

    public async Task<List<Artist>> ListArtistsAsync() =>
        await _db.Users.OfType<Artist>().AsNoTracking()
            .Where(a => a.ArtistStatus == ArtistStatus.Active)
            .ToListAsync();

    
    public async Task<List<Room>> GetRoomsForReassignAsync(int sessionId, DateTime start, DateTime end)
    {
        var active = new[] { SessionStatus.Pending, SessionStatus.Confirmed, SessionStatus.Postponed };
        return await _db.Rooms
            .AsNoTracking()
            .Include(r => r.Studio)
            .Where(r => !_db.Sessions.Any(s =>
                s.Id != sessionId &&
                s.Room!.Id == r.Id &&
                active.Contains(s.SessionStatus) &&
                s.StartTime < end && s.EndTime > start))
            .ToListAsync();
    }

    // Loads Manager (with sessions) and Session (with its manager), then either
    // auto-claims the session if it has no owner, or refuses if someone else owns it.
    // Returns tracked entities so the caller can SaveChanges in one shot.
    private async Task<(Manager mgr, Session ses)> LoadAndClaimAsync(int managerId, int sessionId)
    {
        var mgr = await _db.Users.OfType<Manager>()
            .Include(m => m.ManagedSessions)
            .FirstOrDefaultAsync(m => m.Id == managerId)
            ?? throw new InvalidOperationException("Manager not found.");

        var ses = await _db.Sessions
            .Include(s => s.Manager)
            .FirstOrDefaultAsync(s => s.Id == sessionId)
            ?? throw new InvalidOperationException("Session not found.");

        if (ses.Manager is null)
            mgr.OverseeSession(ses);
        else if (ses.Manager.Id != managerId)
            throw new InvalidOperationException("This session is managed by another manager.");

        return (mgr, ses);
    }
}
