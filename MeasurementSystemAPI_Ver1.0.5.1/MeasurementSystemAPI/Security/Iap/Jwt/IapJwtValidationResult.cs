using MeasurementSystemAPI.Security.Iap.Identity;

namespace MeasurementSystemAPI.Security.Iap.Jwt;

/// <summary>
/// IAP JWTの検証結果
/// </summary>
public sealed class IapJwtValidationResult
{
    public IapExternalIdentity? Identity { get; private init; }
    public bool Succeeded { get; private init; }
    public string? Error { get; private init; }

    /**
     * 成功時の結果を返す
     */
    public static IapJwtValidationResult Success(IapExternalIdentity identity) => new()
    {
        Succeeded = true,
        Identity = identity,
    };

    /**
     * 失敗時の結果を返す
     */
    public static IapJwtValidationResult Fail(string error) => new()
    {
        Succeeded = false,
        Error = error,
    };
}
