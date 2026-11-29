namespace MeasurementSystemAPI.Security.Iap.Jwt;

/// <summary>
/// IAP signed header JWTの検証設定
/// Cloud Run + external identitiesで検証を行うために設定する
/// </summary>
public sealed class IapJwtOptions
{
    public const string SectionName = "IapJwt";

    /// <summary>
    /// 期待する aud
    /// 例: /projects/PROJECT_NUMBER/locations/REGION/services/SERVICE_NAME
    /// </summary>
    public string Audience { get; set; } = string.Empty;

    /// <summary>
    /// 許可する iss
    /// 既定は https://cloud.google.com/iap
    /// </summary>
    public string Issuer { get; set; } = "https://cloud.google.com/iap";

    /// <summary>
    /// 時刻スキュー許容（秒）
    /// </summary>
    public int ClockSkewSeconds { get; set; } = 30;
}
