using MeasurementSystemAPI.Security.Iap.Identity;

namespace MeasurementSystemAPI.Security.Iap.Users;

/// <summary>
/// Identity（sub/email）からアプリユーザーを解決する。未登録は null。
/// </summary>
public interface IAppUserDirectory
{
    Task<AppUserLink?> FindByIdentityAsync(
        IapExternalIdentity identity,
        CancellationToken cancellationToken = default);
}
