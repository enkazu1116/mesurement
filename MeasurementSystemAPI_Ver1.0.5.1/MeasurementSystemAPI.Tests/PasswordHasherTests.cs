using MeasurementSystemAPI.Security.Passwords;
using Xunit;

namespace MeasurementSystemAPI.Tests;

/**
 * MUsers パスワードの BCrypt ハッシュ／照合
 */
public sealed class PasswordHasherTests
{
    [Fact]
    public void Hash_produces_bcrypt_and_verifies()
    {
        var hash = PasswordHasher.Hash("Secret-Pass-123!");
        Assert.True(PasswordHasher.LooksHashed(hash));
        Assert.True(PasswordHasher.Verify("Secret-Pass-123!", hash));
        Assert.False(PasswordHasher.Verify("wrong", hash));
    }

    [Fact]
    public void Verify_accepts_legacy_plaintext_for_migration()
    {
        Assert.True(PasswordHasher.Verify("fvr", "fvr"));
        Assert.False(PasswordHasher.Verify("fvr", "other"));
    }
}
