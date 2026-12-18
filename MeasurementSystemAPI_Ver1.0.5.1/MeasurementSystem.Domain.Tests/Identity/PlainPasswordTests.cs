using System.Text.Json;
using MeasurementSystem.Domain.Identity;
using MeasurementSystem.Domain.Common;

namespace MeasurementSystem.Domain.Tests.Identity;

/**
 * PlainPassword（Read-Once）の不変条件と 1 回読み出しの保証
 */
public sealed class PlainPasswordTests
{
    // ---- 生成: 新しく保存するパスワード ----

    [Fact]
    public void ForNewPassword_通常の値を受け付けて同じ値を返す()
    {
        var password = PlainPassword.ForNewPassword("Secret-Pass-123!");

        Assert.Equal("Secret-Pass-123!", password.Consume());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\n")]
    public void ForNewPassword_未入力と空白だけは拒否する(string? raw)
    {
        var ok = PlainPassword.TryForNewPassword(raw, out var password, out var error);

        Assert.False(ok);
        Assert.Null(password);
        Assert.Equal("パスワードが入力されていません。", error);
        Assert.Throws<DomainValidationException>(() => PlainPassword.ForNewPassword(raw));
    }

    [Fact]
    public void ForNewPassword_UTF8で72バイトちょうどは受け付ける()
    {
        var raw = new string('a', PlainPassword.MaxNewPasswordUtf8Bytes);

        Assert.True(PlainPassword.TryForNewPassword(raw, out _, out _));
    }

    [Fact]
    public void ForNewPassword_UTF8で72バイトを超えると拒否する()
    {
        var raw = new string('a', PlainPassword.MaxNewPasswordUtf8Bytes + 1);

        Assert.False(PlainPassword.TryForNewPassword(raw, out _, out var error));
        Assert.StartsWith("パスワードが長すぎます。", error);
    }

    [Fact]
    public void ForNewPassword_全角は1文字3バイトとして数える()
    {
        // 24 文字 × 3 バイト = 72 バイト（可）、25 文字 = 75 バイト（不可）
        Assert.True(PlainPassword.TryForNewPassword(new string('あ', 24), out _, out _));
        Assert.False(PlainPassword.TryForNewPassword(new string('あ', 25), out _, out _));
    }

    [Fact]
    public void ForNewPassword_前後の空白は取り除かない()
    {
        var password = PlainPassword.ForNewPassword("  pass  ");

        Assert.Equal("  pass  ", password.Consume());
    }

    [Fact]
    public void ForNewPassword_8文字ちょうどは受け付ける()
    {
        Assert.True(PlainPassword.TryForNewPassword("abcd1234", out _, out _));
    }

    [Theory]
    [InlineData("a")]
    [InlineData("pass")]
    [InlineData("abc1234")]
    public void ForNewPassword_8文字未満は拒否する(string raw)
    {
        Assert.False(PlainPassword.TryForNewPassword(raw, out _, out var error));
        Assert.Equal("パスワードは8文字以上で入力してください。", error);
    }

    [Fact]
    public void ForVerification_8文字未満でも既存ユーザーの照合のため受け付ける()
    {
        Assert.True(PlainPassword.TryForVerification("fvr", out var password, out _));
        Assert.Equal("fvr", password.Consume());
    }

    // ---- 生成: 照合用の入力 ----

    [Fact]
    public void ForVerification_72バイトを超えても既存ユーザーの照合のため受け付ける()
    {
        var raw = new string('a', 100);

        Assert.True(PlainPassword.TryForVerification(raw, out var password, out _));
        Assert.Equal(raw, password.Consume());
    }

    [Fact]
    public void ForVerification_上限文字数を超えると拒否する()
    {
        var raw = new string('a', PlainPassword.MaxVerificationLength + 1);

        Assert.False(PlainPassword.TryForVerification(raw, out _, out var error));
        Assert.Equal("パスワードが長すぎます。", error);
        Assert.Throws<DomainValidationException>(() => PlainPassword.ForVerification(raw));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ForVerification_未入力と空白だけは拒否する(string? raw)
    {
        Assert.False(PlainPassword.TryForVerification(raw, out _, out _));
    }

    // ---- Read-Once ----

    [Fact]
    public void Consume_2回目は例外になる()
    {
        var password = PlainPassword.ForNewPassword("Secret-Pass-123!");
        Assert.False(password.IsConsumed);

        password.Consume();

        Assert.True(password.IsConsumed);
        var ex = Assert.Throws<ValueAlreadyConsumedException>(() => password.Consume());
        Assert.Equal(nameof(PlainPassword), ex.TypeName);
        Assert.IsAssignableFrom<InvalidOperationException>(ex);
    }

    [Fact]
    public async Task Consume_並行に呼ばれても値を受け取れるのは1回だけ()
    {
        var password = PlainPassword.ForNewPassword("Secret-Pass-123!");
        using var start = new ManualResetEventSlim(false);

        var tasks = Enumerable.Range(0, 16).Select(_ => Task.Run(() =>
        {
            start.Wait();
            try
            {
                password.Consume();
                return true;
            }
            catch (ValueAlreadyConsumedException)
            {
                return false;
            }
        })).ToArray();

        start.Set();
        var results = await Task.WhenAll(tasks);

        Assert.Single(results, r => r);
    }

    // ---- 漏えい防止 ----

    [Fact]
    public void ToString_と文字列補間は平文を出さない()
    {
        var password = PlainPassword.ForNewPassword("Secret-Pass-123!");

        Assert.Equal("****", password.ToString());
        Assert.Equal("password=****", $"password={password}");
        Assert.False(password.IsConsumed);
    }

    [Fact]
    public void JSONに書き出せない()
    {
        var password = PlainPassword.ForNewPassword("Secret-Pass-123!");

        Assert.Throws<NotSupportedException>(() => JsonSerializer.Serialize(password));
        Assert.Throws<NotSupportedException>(() => JsonSerializer.Serialize(new { Password = password }));
        Assert.False(password.IsConsumed);
    }

    [Fact]
    public void JSONから直接読み込めない()
    {
        Assert.Throws<NotSupportedException>(() => JsonSerializer.Deserialize<PlainPassword>("\"x\""));
    }

    [Fact]
    public void エラーメッセージに入力値を含めない()
    {
        var raw = new string('z', PlainPassword.MaxNewPasswordUtf8Bytes + 1);

        PlainPassword.TryForNewPassword(raw, out _, out var error);
        var ex = Assert.Throws<DomainValidationException>(() => PlainPassword.ForNewPassword(raw));

        Assert.DoesNotContain("zzz", error);
        Assert.DoesNotContain("zzz", ex.Message);
        Assert.Equal(nameof(PlainPassword), ex.TypeName);
    }
}
