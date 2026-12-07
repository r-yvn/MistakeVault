using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using MistakeVault.Models.Entities;

namespace MistakeVault.Services;

public class SignUpForm
{
    public string Username { get; set; } = "";
    public string Nickname { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string AcademicLevel { get; set; } = "";
    public string Password { get; set; } = "";
    public string ConfirmPassword { get; set; } = "";
}

/// <summary>
/// The signed-in student for this browser tab. The user id is kept in encrypted session storage so a page
/// refresh keeps you signed in, backed by the Supabase users table via <see cref="IVaultRepository"/>.
/// </summary>
public partial class AuthState(IVaultRepository repo, ProtectedSessionStorage storage)
{
    private const string Key = "mv_uid";

    public User? User { get; private set; }
    public bool IsReady { get; private set; }
    public event Action? Changed;

    public void NotifyChanged() => Changed?.Invoke();

    public async Task InitializeAsync()
    {
        if (IsReady) return;
        // keep the user logged in across refreshes using encrypted browser session storage
        try
        {
            var stored = await storage.GetAsync<int>(Key);
            if (stored.Success && stored.Value > 0)
                User = await repo.GetUserByIdAsync(stored.Value);
        }
        catch
        {
            // Unreadable or expired storage: treat as signed out.
        }
        IsReady = true;
    }

    public async Task<string?> LoginAsync(string username, string password)
    {
        username = (username ?? "").Trim();
        if (username.Length == 0 || string.IsNullOrEmpty(password))
            return "Enter your username and password.";

        var user = await repo.GetUserByUsernameAsync(username);
        if (user is null || !Passwords.Verify(password, user.PasswordHash))
            return "Incorrect username or password.";

        await SignInAsync(user);
        return null;
    }

    public async Task<string?> SignUpAsync(SignUpForm f)
    {
        f.Username = f.Username.Trim();
        f.Nickname = f.Nickname.Trim();
        f.Phone = f.Phone.Trim();
        f.Email = f.Email.Trim();
        f.AcademicLevel = f.AcademicLevel.Trim();

        if (f.Username.Length == 0 || f.Nickname.Length == 0 || f.Phone.Length == 0 || f.Email.Length == 0
            || f.Password.Length == 0 || f.ConfirmPassword.Length == 0)
            return "Please fill in every field.";
        if (!UsernameRegex().IsMatch(f.Username))
            return "Username must be 3-20 characters: letters, numbers, dots, dashes or underscores.";
        if (!EmailRegex().IsMatch(f.Email))
            return "Enter a valid email address.";
        if (f.Phone.Count(char.IsDigit) is < 7 or > 15 || !PhoneRegex().IsMatch(f.Phone))
            return "Enter a valid phone number.";
        if (f.Password.Length < 8)
            return "Password must be at least 8 characters.";
        if (f.Password != f.ConfirmPassword)
            return "Passwords do not match.";
        // make sure neither username nor email is already used before inserting
        if (await repo.GetUserByUsernameAsync(f.Username) is not null)
            return "That username is already taken.";
        if (await repo.GetUserByEmailAsync(f.Email) is not null)
            return "That email is already registered.";

        var user = await repo.AddUserAsync(new User
        {
            Username = f.Username,
            Nickname = f.Nickname,
            Phone = f.Phone,
            Email = f.Email,
            AcademicLevel = f.AcademicLevel,
            PasswordHash = Passwords.Hash(f.Password),
            CreatedAt = DateTime.UtcNow
        });
        await SignInAsync(user);
        return null;
    }

    public async Task LogoutAsync()
    {
        User = null;
        // keep the user logged in across refreshes using encrypted browser session storage
        try { await storage.DeleteAsync(Key); } catch { }
        NotifyChanged();
    }

    public async Task SaveProfileAsync()
    {
        if (User is null) return;
        await repo.UpdateUserAsync(User);
        NotifyChanged();
    }

    private async Task SignInAsync(User user)
    {
        User = user;
        IsReady = true;
        // keep the user logged in across refreshes using encrypted browser session storage
        try { await storage.SetAsync(Key, user.Id); } catch { }
        NotifyChanged();
    }

    public static bool IsValidEmail(string email) => EmailRegex().IsMatch(email);

    [GeneratedRegex(@"^[A-Za-z0-9._-]{3,20}$")] private static partial Regex UsernameRegex();
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")] private static partial Regex EmailRegex();
    [GeneratedRegex(@"^[0-9+\-\s()]+$")] private static partial Regex PhoneRegex();
}