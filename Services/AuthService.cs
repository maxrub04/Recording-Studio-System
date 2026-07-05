using Microsoft.EntityFrameworkCore;
using Npgsql;
using RecordingStudioSystem.Data;
using RecordingStudioSystem.Models;
using RecordingStudioSystem.Models.ENUMS;

namespace RecordingStudioSystem.Services;

public class AuthService
{
    private readonly AppDbContext _db;
    public AuthService(AppDbContext db) => _db = db;
    
    public async Task<Artist> RegisterArtistAsync(
        string firstName, string lastName, string? middleName,
        string email, string phone, string password,
        ArtistType type, string stageName)
    {
        var artist = Artist.Create(
            DateTime.Now, ArtistStatus.Active, type, stageName,
            firstName, lastName, middleName, email, phone, password);

        _db.Add(artist);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {

            throw new InvalidOperationException("A user with this email already exists.");
        }

        return artist;
    }

    public async Task<User?> LoginAsync(string email, string password)
    {
        var key = email.Trim().ToLower();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == key);
        if (user == null)
            return null;
        if (!user.Login(email, password))
            return null;
        
        if (user is Artist a && a.ArtistStatus != ArtistStatus.Active)
            throw new InvalidOperationException($"This account is {a.ArtistStatus} and cannot sign in.");

        return user;
    }
}
