namespace MeasurementSystemAPI.Security.Iap.Users;

/// <summary>
/// Identity Platform ユーザーとアプリ内 MUsers の紐付け結果
/// </summary>
public sealed class AppUserLink
{
    public required int UserId { get; init; }

    public required string LoginId { get; init; }

    public required string DisplayName { get; init; }

    /// <summary>
    /// アプリ認可ロール（admin / worker 等）
    /// </summary>
    public required string Role { get; init; }
}
