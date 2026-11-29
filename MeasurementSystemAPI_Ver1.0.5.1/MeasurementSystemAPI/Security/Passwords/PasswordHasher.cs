namespace MeasurementSystemAPI.Security.Passwords;

/**
 * MUsers.password 用の BCrypt ハッシュ。平文保存しない。
 * 旧平文行は Verify 時に検出できるよう互換チェックを残す。
 */
public static class PasswordHasher
{
    public static string Hash(string plainPassword)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plainPassword);
        return BCrypt.Net.BCrypt.HashPassword(plainPassword);
    }

    public static bool Verify(string plainPassword, string? stored)
    {
        if (string.IsNullOrWhiteSpace(plainPassword) || string.IsNullOrWhiteSpace(stored))
        {
            return false;
        }

        // BCrypt ハッシュ（$2a$ / $2b$ / $2y$）
        if (stored.StartsWith("$2", StringComparison.Ordinal))
        {
            return BCrypt.Net.BCrypt.Verify(plainPassword, stored);
        }

        // 移行前の平文（検証のみ。書き込み経路では常に Hash する）
        return string.Equals(plainPassword, stored, StringComparison.Ordinal);
    }

    public static bool LooksHashed(string? stored) =>
        !string.IsNullOrWhiteSpace(stored) && stored.StartsWith("$2", StringComparison.Ordinal);
}
