using BCrypt.Net;

namespace RecordingStudioSystem.Services;

public static class PasswordService
{

    private const int WorkFactor = 12;
    
    public static string Hash(string plainPassword)
    {
        if (string.IsNullOrWhiteSpace(plainPassword))
            throw new ArgumentException("Password cannot be empty.");
        return BCrypt.Net.BCrypt.EnhancedHashPassword(plainPassword, WorkFactor);
    }
    
    public static bool Verify(string plainPassword, string hashedPassword)
    {
        if (string.IsNullOrWhiteSpace(plainPassword)) return false;
        if (string.IsNullOrWhiteSpace(hashedPassword)) return false;
        return BCrypt.Net.BCrypt.EnhancedVerify(plainPassword, hashedPassword);
    }
}
