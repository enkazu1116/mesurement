using MeasurementSystem.Domain.Common;

namespace MeasurementSystem.Domain.Identity;

/// <summary>
/// ログイン ID（DB 列上限 10 文字・前後空白不可）を表すドメインプリミティブ。
/// </summary>
public sealed record LoginId
{
    public const int MaxLength = 10;

    public string Value { get; }

    private LoginId(string value) => Value = value;

    public static LoginId Create(string? raw) =>
        TryCreate(raw, out var value, out var error)
            ? value!
            : throw new DomainValidationException("LOGIN_ID_INVALID", error!);

    public static bool TryCreate(string? raw, out LoginId? value, out string? error)
    {
        var trimmed = raw?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            value = null;
            error = "ログインIDを入力してください。";
            return false;
        }

        if (trimmed.Length > MaxLength)
        {
            value = null;
            error = $"ログインIDは {MaxLength} 文字以内で入力してください。";
            return false;
        }

        if (trimmed.Any(char.IsWhiteSpace))
        {
            value = null;
            error = "ログインIDに空白は使用できません。";
            return false;
        }

        value = new LoginId(trimmed);
        error = null;
        return true;
    }

    public override string ToString() => Value;
}

/// <summary>
/// システム内のユーザーロール（文字列リテラル散在を防ぐための型安全なロール表現）。
/// </summary>
public sealed record UserRole
{
    public static readonly UserRole Admin = new("ROLE_ADMIN", "システム管理者");
    public static readonly UserRole Manager = new("ROLE_MANAGER", "管理者");
    public static readonly UserRole Worker = new("ROLE_USER", "作業者");

    public string Code { get; }
    public string DisplayName { get; }

    private UserRole(string code, string displayName)
    {
        Code = code;
        DisplayName = displayName;
    }

    public bool CanManageMasters => this == Admin || this == Manager;

    public static UserRole Parse(string? raw)
    {
        var normalized = raw?.Trim();
        return normalized switch
        {
            "ROLE_ADMIN" or "システム管理者" => Admin,
            "ROLE_MANAGER" or "管理者" => Manager,
            "ROLE_USER" or "作業者" or "一般" => Worker,
            _ => throw new DomainValidationException("ROLE_INVALID", $"未定義のロールです: {raw}"),
        };
    }

    public override string ToString() => Code;
}
