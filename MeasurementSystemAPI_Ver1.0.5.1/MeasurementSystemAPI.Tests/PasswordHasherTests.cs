using MeasurementSystem.Domain.Identity;
using MeasurementSystem.Domain.Shared;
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
        var hash = PasswordHasher.Hash(PlainPassword.ForNewPassword("Secret-Pass-123!"));
        Assert.True(PasswordHasher.LooksHashed(hash));
        Assert.True(PasswordHasher.Verify(PlainPassword.ForVerification("Secret-Pass-123!"), hash));
        Assert.False(PasswordHasher.Verify(PlainPassword.ForVerification("wrong"), hash));
    }

    [Fact]
    public void Verify_accepts_legacy_plaintext_for_migration()
    {
        Assert.True(PasswordHasher.Verify(PlainPassword.ForVerification("fvr"), "fvr"));
        Assert.False(PasswordHasher.Verify(PlainPassword.ForVerification("fvr"), "other"));
    }

    [Fact]
    public void Hash_and_Verify_consume_the_plain_password()
    {
        var forHash = PlainPassword.ForNewPassword("Secret-Pass-123!");
        var hash = PasswordHasher.Hash(forHash);
        Assert.True(forHash.IsConsumed);
        Assert.Throws<ValueAlreadyConsumedException>(() => PasswordHasher.Hash(forHash));

        var forVerify = PlainPassword.ForVerification("Secret-Pass-123!");
        PasswordHasher.Verify(forVerify, hash);
        Assert.True(forVerify.IsConsumed);
        Assert.Throws<ValueAlreadyConsumedException>(() => PasswordHasher.Verify(forVerify, hash));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Verify_consumes_input_even_when_stored_value_is_missing(string? stored)
    {
        var password = PlainPassword.ForVerification("fvr");

        Assert.False(PasswordHasher.Verify(password, stored));
        Assert.True(password.IsConsumed);
    }
}
