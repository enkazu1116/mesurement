using MeasurementSystem.Domain.Identity;

namespace MeasurementSystemAPI.Security.Passwords;

/**
 * MUsers.password 用の BCrypt ハッシュ。平文保存しない。
 * 旧平文行は Verify 時に検出できるよう互換チェックを残す。
 *
 * 平文は Read-Once の PlainPassword で受け取り、ここで 1 回だけ取り出して使い切る。
 */
public static class PasswordHasher
{
    public static string Hash(PlainPassword password)
    {
        ArgumentNullException.ThrowIfNull(password);
        return BCrypt.Net.BCrypt.HashPassword(password.Consume());
    }

    public static bool Verify(PlainPassword password, string? stored)
    {
        ArgumentNullException.ThrowIfNull(password);

        // 照合結果にかかわらず、入力は必ずここで使い切る
        var plain = password.Consume();

        if (string.IsNullOrWhiteSpace(stored))
        {
            return false;
        }

        // BCrypt ハッシュ（$2a$ / $2b$ / $2y$）
        if (LooksHashed(stored))
        {
            return BCrypt.Net.BCrypt.Verify(plain, stored);
        }

        // 移行前の平文（検証のみ。書き込み経路では常に Hash する）
        return string.Equals(plain, stored, StringComparison.Ordinal);
    }

    public static bool LooksHashed(string? stored) =>
        !string.IsNullOrWhiteSpace(stored) && stored.StartsWith("$2", StringComparison.Ordinal);
}
