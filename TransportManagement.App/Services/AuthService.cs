using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TransportManagement.App.Data;
using TransportManagement.App.Models;

namespace TransportManagement.App.Services;

public static class PasswordHasher
{
    public static string ComputeSha256(string plainText)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(plainText));
        return Convert.ToHexString(bytes);
    }

    public static bool VerifySha256(string plainText, string storedHexHash)
    {
        if (string.IsNullOrWhiteSpace(storedHexHash))
            return false;

        var computedBytes = Encoding.UTF8.GetBytes(ComputeSha256(plainText));
        var storedBytes = Encoding.UTF8.GetBytes(storedHexHash.Trim().ToUpperInvariant());
        return computedBytes.Length == storedBytes.Length &&
               CryptographicOperations.FixedTimeEquals(computedBytes, storedBytes);
    }
}

public sealed class SessionService
{
    public User? CurrentUser { get; private set; }

    public int UserId => CurrentUser?.UserId ?? 0;
    public string FullName => CurrentUser?.FullName ?? string.Empty;
    public string Username => CurrentUser?.Username ?? string.Empty;
    public string RoleName => CurrentUser?.Role?.RoleName ?? string.Empty;
    public int RoleId => CurrentUser?.RoleId ?? 0;

    public bool IsManager => string.Equals(RoleName, "Manager", StringComparison.OrdinalIgnoreCase);
    public bool IsDispecer => string.Equals(RoleName, "Dispecer", StringComparison.OrdinalIgnoreCase);
    public bool IsSofer => string.Equals(RoleName, "Sofer", StringComparison.OrdinalIgnoreCase);
    public bool IsManagerOrDispecer => IsManager || IsDispecer;

    public void SetUser(User user) => CurrentUser = user;
    public void Clear() => CurrentUser = null;
}

public sealed class AuthService
{
    public async Task<(bool Success, User? User, string Message)> LoginAsync(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            return (false, null, "Introduceti numele de utilizator si parola.");

        var normalized = username.Trim();

        await using var db = DbContextFactory.Create();
        var user = await db.Users
            .Include(u => u.Role)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username == normalized);

        if (user is null)
        {
            db.LoginAuditLogs.Add(new LoginAuditLog
            {
                Username = normalized,
                IsSuccess = false,
                Notes = "Utilizator inexistent"
            });
            await db.SaveChangesAsync();
            return (false, null, "Utilizator sau parola incorecta.");
        }

        if (!user.IsActive)
        {
            db.LoginAuditLogs.Add(new LoginAuditLog
            {
                UserId = user.UserId,
                Username = normalized,
                IsSuccess = false,
                Notes = "Cont dezactivat"
            });
            await db.SaveChangesAsync();
            return (false, null, "Contul este dezactivat. Contactati Managerul.");
        }

        if (!PasswordHasher.VerifySha256(password, user.PasswordHash))
        {
            db.LoginAuditLogs.Add(new LoginAuditLog
            {
                UserId = user.UserId,
                Username = normalized,
                IsSuccess = false,
                Notes = "Parola gresita"
            });
            await db.SaveChangesAsync();
            return (false, null, "Utilizator sau parola incorecta.");
        }

        db.LoginAuditLogs.Add(new LoginAuditLog
        {
            UserId = user.UserId,
            Username = user.Username,
            IsSuccess = true,
            Notes = $"Autentificare reusita ({user.Role.RoleName})"
        });
        await db.SaveChangesAsync();

        return (true, user, "Autentificare reusita.");
    }

    public async Task<(bool Success, string Message)> ChangePasswordAsync(int userId, string currentPassword, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            return (false, "Parola noua trebuie sa aiba cel putin 6 caractere.");

        await using var db = DbContextFactory.Create();
        var user = await db.Users.FirstOrDefaultAsync(u => u.UserId == userId);
        if (user is null)
            return (false, "Utilizatorul nu a fost gasit.");

        if (!PasswordHasher.VerifySha256(currentPassword, user.PasswordHash))
            return (false, "Parola curenta este incorecta.");

        user.PasswordHash = PasswordHasher.ComputeSha256(newPassword);
        await db.SaveChangesAsync();
        return (true, "Parola a fost actualizata cu succes.");
    }
}
