using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json.Serialization;
using MeasurementSystem.Domain.Shared;

namespace MeasurementSystem.Domain.Identity;

/// <summary>
/// 平文パスワード（Read-Once オブジェクト）。設計カタログ RO-1。
/// </summary>
/// <remarks>
/// <para>
/// 値は <see cref="Consume"/> で 1 回だけ取り出せる。2 回目は
/// <see cref="ValueAlreadyConsumedException"/> を投げる。ハッシュ化か照合の 1 回で使い切る前提。
/// </para>
/// <para>
/// <see cref="ToString"/> はマスク文字列を返し、JSON シリアライズは例外になる。
/// 等価比較は提供しない（参照の同一性のみ）。
/// </para>
/// <para>
/// 生成方法は用途で 2 つに分かれる。
/// <list type="bullet">
/// <item><see cref="ForNewPassword"/>: これから保存するパスワード。BCrypt の上限（UTF-8 で 72 バイト）を守る。</item>
/// <item><see cref="ForVerification"/>: 保存済みの値と照合する入力。既存ユーザーを締め出さないよう 72 バイト制限はかけない。</item>
/// </list>
/// 新しいパスワードは 8 文字以上（カタログ §6 Q3 で決定）。照合用の入力には最小文字数をかけない
/// （ルール決定前に登録された短いパスワードのユーザーもログインできるようにするため）。
/// </para>
/// <para>
/// 前後の空白は取り除かない。空白もパスワードの一部として扱う。
/// </para>
/// </remarks>
[DebuggerDisplay("PlainPassword(****)")]
[JsonConverter(typeof(NotSerializableJsonConverter<PlainPassword>))]
public sealed class PlainPassword
{
    /// <summary>新しいパスワードの最小文字数。</summary>
    public const int MinNewPasswordLength = 8;

    /// <summary>BCrypt がハッシュに使う最大バイト数。これを超える部分は照合で区別されない。</summary>
    public const int MaxNewPasswordUtf8Bytes = 72;

    /// <summary>照合用入力の上限文字数。極端に長い入力でハッシュ計算を浪費させないための上限。</summary>
    public const int MaxVerificationLength = 1024;

    private const string Mask = "****";

    private string? _value;

    private PlainPassword(string value) => _value = value;

    /// <summary>まだ読み出していなければ false。</summary>
    public bool IsConsumed => Volatile.Read(ref _value) is null;

    /// <summary>新しく保存するパスワードを生成する。不正なら <see cref="DomainValidationException"/>。</summary>
    public static PlainPassword ForNewPassword(string? raw) =>
        TryForNewPassword(raw, out var password, out var error)
            ? password
            : throw new DomainValidationException(nameof(PlainPassword), error);

    /// <summary>新しく保存するパスワードの生成を試みる。</summary>
    public static bool TryForNewPassword(
        string? raw,
        [NotNullWhen(true)] out PlainPassword? password,
        [NotNullWhen(false)] out string? error)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            password = null;
            error = "パスワードが入力されていません。";
            return false;
        }

        if (raw.Length < MinNewPasswordLength)
        {
            password = null;
            error = $"パスワードは{MinNewPasswordLength}文字以上で入力してください。";
            return false;
        }

        if (Encoding.UTF8.GetByteCount(raw) > MaxNewPasswordUtf8Bytes)
        {
            password = null;
            error = $"パスワードが長すぎます。半角英数字なら{MaxNewPasswordUtf8Bytes}文字以内で入力してください（全角文字は1文字を3文字分として数えます）。";
            return false;
        }

        password = new PlainPassword(raw);
        error = null;
        return true;
    }

    /// <summary>照合に使う入力を生成する。不正なら <see cref="DomainValidationException"/>。</summary>
    public static PlainPassword ForVerification(string? raw) =>
        TryForVerification(raw, out var password, out var error)
            ? password
            : throw new DomainValidationException(nameof(PlainPassword), error);

    /// <summary>照合に使う入力の生成を試みる。</summary>
    public static bool TryForVerification(
        string? raw,
        [NotNullWhen(true)] out PlainPassword? password,
        [NotNullWhen(false)] out string? error)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            password = null;
            error = "パスワードが入力されていません。";
            return false;
        }

        if (raw.Length > MaxVerificationLength)
        {
            password = null;
            error = "パスワードが長すぎます。";
            return false;
        }

        password = new PlainPassword(raw);
        error = null;
        return true;
    }

    /// <summary>
    /// 平文を取り出す。2 回目以降は <see cref="ValueAlreadyConsumedException"/>。
    /// 複数スレッドから呼ばれても、値を受け取れるのは 1 回だけ。
    /// </summary>
    public string Consume() =>
        Interlocked.Exchange(ref _value, null)
        ?? throw new ValueAlreadyConsumedException(nameof(PlainPassword));

    /// <summary>常にマスク文字列を返す。ログや例外メッセージに平文が出ないようにするため。</summary>
    public override string ToString() => Mask;
}
