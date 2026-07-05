using System.Text.RegularExpressions;
using RecordingStudioSystem.Services;

namespace RecordingStudioSystem.Models;

public abstract class User
{

    private static readonly Regex EmailRegex =
        new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    private static readonly Dictionary<string, User> _extent = new();

    public static IReadOnlyCollection<User> GetExtent() => _extent.Values.ToList().AsReadOnly();

    public static User? Find(string email) =>
        _extent.TryGetValue(email.Trim().ToLower(), out var user) ? user : null;

    internal static void RestoreToExtent(User user) => _extent.TryAdd(user.Email, user);

    public int Id { get; private set; }

    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public string? MiddleName { get; private set; }
    public string Email { get; private set; } = null!;
    public string Phone { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;

    public Manager? Manager { get; private set; }
    
    protected User() { }

    protected User(
        string firstName,
        string lastName,
        string? middleName,
        string email,
        string phone,
        string password)
    {
        if (string.IsNullOrWhiteSpace(firstName))
            throw new ArgumentException("First name cannot be empty.");
        if (string.IsNullOrWhiteSpace(lastName))
            throw new ArgumentException("Last name cannot be empty.");
        if (string.IsNullOrWhiteSpace(phone))
            throw new ArgumentException("Phone cannot be empty.");
        if (string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("Password cannot be empty.");

        var key = NormalizeEmail(email);

        if (_extent.ContainsKey(key))
            throw new InvalidOperationException($"User with email '{key}' already exists.");

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        MiddleName = middleName?.Trim();
        Email = key;
        Phone = phone.Trim();
        PasswordHash = PasswordService.Hash(password);

        _extent[key] = this;
    }

    public bool Login(string email, string password) =>
        Email == email.Trim().ToLower() && PasswordService.Verify(password, PasswordHash);

    public void Logout() { }

    public void UpdateProfile(
        string firstName,
        string lastName,
        string? middleName,
        string phone,
        string email)
    {
        if (string.IsNullOrWhiteSpace(firstName)) throw new ArgumentException("First name cannot be empty.");
        if (string.IsNullOrWhiteSpace(lastName))  throw new ArgumentException("Last name cannot be empty.");
        if (string.IsNullOrWhiteSpace(phone))     throw new ArgumentException("Phone cannot be empty.");

        var newKey = NormalizeEmail(email);
        if (newKey != Email && _extent.ContainsKey(newKey))
            throw new InvalidOperationException($"User with email '{newKey}' already exists.");

        _extent.Remove(Email);
        Email = newKey;
        _extent[newKey] = this;

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        MiddleName = middleName?.Trim();
        Phone = phone.Trim();
    }

    public void UpdatePassword(string oldPassword, string newPassword)
    {
        if (!PasswordService.Verify(oldPassword, PasswordHash))
            throw new ArgumentException("Old password is incorrect.");
        if (string.IsNullOrWhiteSpace(newPassword))
            throw new ArgumentException("New password cannot be empty.");
        if (PasswordService.Verify(newPassword, PasswordHash))
            throw new ArgumentException("New password must be different from the old one.");
        PasswordHash = PasswordService.Hash(newPassword);
    }

    private static string NormalizeEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email cannot be empty.");
        var normalized = email.Trim().ToLower();
        if (!EmailRegex.IsMatch(normalized))
            throw new ArgumentException("Invalid email format.");
        return normalized;
    }

    internal void AssignManager(Manager manager)
    {
        if (Manager != null && Manager != manager)
            throw new InvalidOperationException("This user is already managed by another manager.");
        Manager = manager;
    }

    internal void UnassignManager() => Manager = null;

    public override string ToString() =>
        $"User: {FirstName} {LastName}, Email: {Email}";
}
