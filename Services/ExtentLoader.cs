using RecordingStudioSystem.Data;
using RecordingStudioSystem.Models;

namespace RecordingStudioSystem.Services;

public static class ExtentLoader
{

    public static void Load(AppDbContext db)
    {

        var users = db.Users.ToList();
        var studios = db.Studios.ToList();
        var rooms = db.Rooms.ToList();
        var equipment = db.Equipment.ToList();
        var maintenance = db.MaintenanceRecords.ToList();
        var sessions = db.Sessions.ToList();
        var reviews = db.Reviews.ToList();

        foreach (var u in users)
        {
            switch (u)
            {
                case Manager m: Manager.RestoreToExtent(m); break;
                case Producer p: Producer.RestoreToExtent(p); break;
                case StudioTechnician t: StudioTechnician.RestoreToExtent(t); break;
                case Artist a: Artist.RestoreToExtent(a); break;
                default: User.RestoreToExtent(u); break;
            }
        }

        foreach (var s in studios) Studio.RestoreToExtent(s);
        foreach (var r in rooms) Room.RestoreToExtent(r);
        foreach (var e in equipment) Equipment.RestoreToExtent(e);
        foreach (var m in maintenance) MaintenanceRecord.RestoreToExtent(m);
        foreach (var s in sessions) Session.RestoreToExtent(s);
        foreach (var rv in reviews) Review.RestoreToExtent(rv);
    }
}
