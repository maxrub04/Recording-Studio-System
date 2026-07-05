using Microsoft.EntityFrameworkCore;
using RecordingStudioSystem.Data;
using RecordingStudioSystem.Models;
using RecordingStudioSystem.Models.ENUMS;

namespace RecordingStudioSystem.Services;

public static class SeedData
{
    public const string ManagerEmail   = "anna@studio.com";   public const string ManagerPassword   = "manager123";
    public const string ProducerEmail  = "bob@studio.com";    public const string ProducerPassword  = "producer123";
    public const string TechEmail      = "carl@studio.com";   public const string TechPassword      = "tech123";
    public const string DemoArtistEmail = "demo.artist@example.com"; public const string DemoArtistPassword = "demo123";

    public static async Task EnsureSeededAsync(AppDbContext db)
    {
        await EnsureStudioAndStaffAsync(db);
        await EnsureDemoArtistAndSessionsAsync(db);
    }
    

    private static async Task EnsureStudioAndStaffAsync(AppDbContext db)
    {
        if (await db.Studios.AnyAsync()) return;


        var studio = Studio.Create(
            name: "Sound Lab", address: "123 Music Ave", contactEmail: "info@soundlab.com",
            openTime: new TimeOnly(9, 0), closeTime: new TimeOnly(23, 0));

        Room.Create(studio, number: 1, RoomType.ControlRoom,    capacity: 6, hourlyRate: 50m, description: "Main control room");
        Room.Create(studio, number: 2, RoomType.IsolationBooth, capacity: 2, hourlyRate: 30m);
        Room.Create(studio, number: 3, RoomType.MasteringRoom,  capacity: 4, hourlyRate: 70m);
        
        var hireDate = DateTime.UtcNow.AddYears(-1);

        var manager = Manager.Create("Operations",
            hireDate, hourlyRate: 40m, EmployeeStatus.Active,
            firstName: "Anna", lastName: "Smith", middleName: null,
            email: ManagerEmail, phone: "+10000000001", password: ManagerPassword);

        var producer = Producer.Create(new List<Genre> { Genre.HipHop, Genre.Pop }, royaltyRate: 15m,
            hireDate, hourlyRate: 35m, EmployeeStatus.Active,
            firstName: "Bob", lastName: "Johnson", middleName: null,
            email: ProducerEmail, phone: "+10000000002", password: ProducerPassword);

        var tech = StudioTechnician.Create(new List<Certification> { Certification.ProTools, Certification.Microphones },
            hireDate, hourlyRate: 30m, EmployeeStatus.Active,
            firstName: "Carl", lastName: "Reed", middleName: null,
            email: TechEmail, phone: "+10000000003", password: TechPassword);

        db.AddRange(studio, manager, producer, tech);
        await db.SaveChangesAsync();
    }

    

    private static async Task EnsureDemoArtistAndSessionsAsync(AppDbContext db)
    {
        if (await db.Users.OfType<Artist>().AnyAsync(a => a.Email == DemoArtistEmail))
            return;

        var manager = await db.Users.OfType<Manager>()
            .Include(m => m.ManagedSessions)
            .FirstOrDefaultAsync();

        var producer = await db.Users.OfType<Producer>()
            .Include(e => e.Sessions)
            .FirstOrDefaultAsync();

        var tech = await db.Users.OfType<StudioTechnician>()
            .Include(e => e.Sessions)
            .FirstOrDefaultAsync();

        var rooms = await db.Rooms.Include(r => r.Studio).ToListAsync();
        if (manager is null || rooms.Count < 3) return;

        var artist = Artist.Create(
            joinDate: DateTime.UtcNow.AddMonths(-3),
            artistStatus: ArtistStatus.Active, artistType: ArtistType.Solo, stageName: "TestStar",
            firstName: "Demo", lastName: "Test", middleName: null,
            email: DemoArtistEmail, phone: "+10000000099", password: DemoArtistPassword);
        db.Add(artist);

        var artist2 = Artist.Create(
            joinDate: DateTime.UtcNow.AddMonths(-1),
            artistStatus: ArtistStatus.Active, artistType: ArtistType.Band, stageName: "NightOwls",
            firstName: "Lena", lastName: "Garcia", middleName: null,
            email: "lena.garcia@example.com", phone: "+10000000088", password: "demo123");
        db.Add(artist2);

        Session MakeSession(Artist a, int dayOffset, int hour, int durationHours, Room room, string? description = null)
        {
            var start = DateTime.UtcNow.AddDays(dayOffset).Date.AddHours(hour);
            var end = start.AddHours(durationHours);
            return a.BookSession(room, start, end, description);
        }

        var pending = MakeSession(artist, 7, 10, 2, rooms[0], "Vocal recording");
        pending.AddArtist(artist2);

        var confirmed = MakeSession(artist, 8, 14, 2, rooms[1], "Drum tracking");
        confirmed.AddArtist(artist2);
        manager.OverseeSession(confirmed);
        manager.ConfirmSession(confirmed);
        if (producer != null) manager.AssignEmployeeToSession(confirmed, producer);
        if (tech != null) manager.AssignEmployeeToSession(confirmed, tech);

        var paid = MakeSession(artist, 9, 11, 2, rooms[0], "Mixing");
        manager.OverseeSession(paid);
        manager.ConfirmSession(paid);
        manager.RecordPayment(paid);
        if (producer != null) manager.AssignEmployeeToSession(paid, producer);

        var completed = MakeSession(artist, 10, 15, 2, rooms[1], "Final master");
        completed.AddArtist(artist2);
        manager.OverseeSession(completed);
        manager.ConfirmSession(completed);
        manager.RecordPayment(completed);
        if (producer != null) manager.AssignEmployeeToSession(completed, producer);
        if (tech != null) manager.AssignEmployeeToSession(completed, tech);
        manager.CompleteSession(completed);
        var review = artist.GiveReview(completed, rating: 5,
            comment: "Excellent room and engineer — great take!");
        db.Add(review);

        var cancelled = MakeSession(artist, 11, 9, 2, rooms[2], "Tracking session");
        cancelled.Cancel(null);

        var artist2session = MakeSession(artist2, 12, 13, 3, rooms[2], "Band rehearsal recording");
        manager.OverseeSession(artist2session);
        manager.ConfirmSession(artist2session);
        if (tech != null) manager.AssignEmployeeToSession(artist2session, tech);

        await db.SaveChangesAsync();
    }
}
