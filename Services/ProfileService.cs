using Microsoft.EntityFrameworkCore;
using Npgsql;
using RecordingStudioSystem.Data;
using RecordingStudioSystem.Models;

namespace RecordingStudioSystem.Services;

public class ProfileService
{
    private readonly AppDbContext _db;
    public ProfileService(AppDbContext db) => _db = db;

    public async Task<User> UpdateProfileAsync(
        int userId, string firstName, string lastName, string? middleName, string phone, string email)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new InvalidOperationException("User not found.");

        user.UpdateProfile(firstName, lastName, middleName, phone, email);
        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            throw new InvalidOperationException("A user with this email already exists.");
        }
        return user;
    }

    public async Task UpdatePasswordAsync(int userId, string oldPassword, string newPassword)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new InvalidOperationException("User not found.");
        
        user.UpdatePassword(oldPassword, newPassword);
        await _db.SaveChangesAsync();
    }
}
