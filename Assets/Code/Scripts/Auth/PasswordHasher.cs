using System;
using System.Security.Cryptography;

/// <summary>
/// Cross-platform password hashing (PBKDF2-SHA256) compatible with both Unity (.NET)
/// and WebLading (Node.js crypto.pbkdf2Sync).
/// Format: pbkdf2_sha256$<iterations>$<base64Salt>$<base64Hash>
/// </summary>
public static class PasswordHasher
{
    private const string Prefix = "pbkdf2_sha256";
    private const int DefaultIterations = 100000;
    private const int SaltSize = 16;
    private const int KeySize = 32;

    public static string HashPassword(string password)
    {
        if (string.IsNullOrEmpty(password))
            throw new ArgumentException("Password cannot be empty.", nameof(password));

        byte[] salt = new byte[SaltSize];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(salt);
        }

        byte[] hash = DeriveKey(password, salt, DefaultIterations, KeySize);
        return $"{Prefix}${DefaultIterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public static bool IsHashed(string storedPassword)
    {
        return !string.IsNullOrEmpty(storedPassword) &&
               (storedPassword.StartsWith(Prefix + "$", StringComparison.Ordinal) ||
                storedPassword.StartsWith("$2a$", StringComparison.Ordinal) ||
                storedPassword.StartsWith("$2b$", StringComparison.Ordinal) ||
                storedPassword.StartsWith("$2y$", StringComparison.Ordinal));
    }

    /// <summary>
    /// Verifies password against stored PBKDF2 hash.
    /// Also supports legacy plain-text accounts so older test users can log in
    /// and be transparently migrated to PBKDF2 by AuthManager.
    /// </summary>
    public static bool VerifyPassword(string inputPassword, string storedPassword, out bool needsUpgrade)
    {
        needsUpgrade = false;
        if (string.IsNullOrEmpty(inputPassword) || string.IsNullOrEmpty(storedPassword))
            return false;

        if (storedPassword.StartsWith(Prefix + "$", StringComparison.Ordinal))
        {
            string[] parts = storedPassword.Split('$');
            if (parts.Length != 4) return false;
            if (!int.TryParse(parts[1], out int iterations) || iterations < 1000) return false;

            try
            {
                byte[] salt = Convert.FromBase64String(parts[2]);
                byte[] expectedHash = Convert.FromBase64String(parts[3]);
                byte[] actualHash = DeriveKey(inputPassword, salt, iterations, expectedHash.Length);
                return FixedTimeEquals(actualHash, expectedHash);
            }
            catch
            {
                return false;
            }
        }

        // Bcrypt hashes from older WebLading local accounts cannot be verified directly without a bcrypt DLL
        if (storedPassword.StartsWith("$2a$", StringComparison.Ordinal) ||
            storedPassword.StartsWith("$2b$", StringComparison.Ordinal) ||
            storedPassword.StartsWith("$2y$", StringComparison.Ordinal))
        {
            return false;
        }

        // Legacy plaintext fallback (marks account for transparent PBKDF2 upgrade on login)
        if (string.Equals(inputPassword, storedPassword, StringComparison.Ordinal))
        {
            needsUpgrade = true;
            return true;
        }

        return false;
    }

    private static byte[] DeriveKey(string password, byte[] salt, int iterations, int length)
    {
        using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
        {
            return pbkdf2.GetBytes(length);
        }
    }

    private static bool FixedTimeEquals(byte[] a, byte[] b)
    {
        if (a == null || b == null || a.Length != b.Length)
            return false;

        int diff = 0;
        for (int i = 0; i < a.Length; i++)
            diff |= a[i] ^ b[i];
        return diff == 0;
    }
}
