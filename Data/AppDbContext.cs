using Microsoft.EntityFrameworkCore;
using RecordingStudioSystem.Models;

namespace RecordingStudioSystem.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    
    public DbSet<User> Users => Set<User>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Studio> Studios => Set<Studio>();

    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();

    protected override void OnModelCreating(ModelBuilder b)
    {

        // EF Core uses backing fields (_artists, _sessions, etc.), not setters.
        // Models expose IReadOnlyList<T>, and EF still rehydrates them correctly on load.
        b.UsePropertyAccessMode(PropertyAccessMode.PreferField);


        b.Entity<AudioInterface>();
        b.Entity<Microphone>();
        b.Entity<MixingConsole>();
        b.Entity<StudioMonitor>();


        b.Entity<User>().HasIndex(u => u.Email).IsUnique();
        b.Entity<Equipment>().HasIndex(e => e.SerialNumber).IsUnique();
        b.Entity<Studio>().HasIndex(s => s.Name).IsUnique();


        b.Entity<Room>().Property(r => r.HourlyRate).HasPrecision(18, 2);
        b.Entity<Equipment>().Property(e => e.Price).HasPrecision(18, 2);
        b.Entity<Employee>().Property(e => e.HourlyRate).HasPrecision(18, 2);
        b.Entity<Producer>().Property(p => p.RoyaltyRate).HasPrecision(5, 2); 
        b.Entity<Session>().Property(s => s.CancellationFee).HasPrecision(18, 2);

        
        b.Entity<User>().Property(u => u.Email).HasMaxLength(256);
        b.Entity<Equipment>().Property(e => e.SerialNumber).HasMaxLength(100);
        b.Entity<Studio>().Property(s => s.Name).HasMaxLength(200);
        
        
        b.Entity<Producer>().PrimitiveCollection("_genres").HasColumnName("Genres");
        b.Entity<StudioTechnician>().PrimitiveCollection("_certifications").HasColumnName("Certifications");


        b.Entity<Manager>()
            .HasMany(m => m.ManagedUsers)
            .WithOne(u => u.Manager)
            .OnDelete(DeleteBehavior.SetNull);
        
        b.Entity<Manager>()
            .HasMany(m => m.Subordinates)
            .WithMany(m => m.Supervisors)
            .UsingEntity(j => j.ToTable("ManagerSupervisions"));
        
        b.Entity<Manager>()
            .HasMany(m => m.ManagedSessions)
            .WithOne(s => s.Manager)
            .OnDelete(DeleteBehavior.SetNull);

        b.Entity<Session>()
            .HasMany(s => s.Artists)
            .WithMany(a => a.Sessions)
            .UsingEntity(j => j.ToTable("ArtistSessions"));
        
        b.Entity<Artist>()
            .HasMany(a => a.Reviews)
            .WithOne(r => r.Artist)
            .OnDelete(DeleteBehavior.Cascade);


        b.Entity<Session>()
            .HasOne(s => s.Review)
            .WithOne(r => r.Session)
            .HasForeignKey<Review>("SessionId")
            .OnDelete(DeleteBehavior.SetNull);
        
        b.Entity<Session>()
            .HasMany(s => s.Employees)
            .WithMany(e => e.Sessions)
            .UsingEntity(j => j.ToTable("EmployeeSessions"));
        
        b.Entity<Room>()
            .HasMany(r => r.Sessions)
            .WithOne(s => s.Room)
            .OnDelete(DeleteBehavior.Restrict);
        
        b.Entity<Studio>()
            .HasMany(s => s.Rooms)
            .WithOne(r => r.Studio)
            .OnDelete(DeleteBehavior.Cascade);
        
        b.Entity<Room>()
            .HasMany(r => r.Equipment)
            .WithOne(e => e.Room)
            .OnDelete(DeleteBehavior.SetNull);


        b.Entity<Equipment>()
            .HasMany(e => e.Technicians)
            .WithMany(t => t.AssignedEquipment)
            .UsingEntity(j => j.ToTable("EquipmentTechnicians"));
        
        b.Entity<Room>()
            .HasMany(r => r.Technicians)
            .WithMany(t => t.Rooms)
            .UsingEntity(j => j.ToTable("RoomTechnicians"));

        b.Entity<Equipment>()
            .HasMany(e => e.MaintenanceHistory)
            .WithOne(m => m.Equipment)
            .OnDelete(DeleteBehavior.Cascade);
        
        b.Entity<Equipment>().Navigation(e => e.MaintenanceHistory).HasField("_history");
        b.Entity<StudioTechnician>().Navigation(t => t.AssignedEquipment).HasField("_equipment");
    }
}
