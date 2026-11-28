using System.Security.Cryptography;
using MeasurementSystemAPI.Security.Iap;
using Microsoft.IdentityModel.Tokens;

namespace MeasurementSystemAPI.Tests;

/**
 * 統合テスト用 IAP JWT 発行。LoginId は EnsureAuthUsers で投入する固定値と一致させる。
 */
internal static class TestJwt
{
    public const string WorkerLoginId = "integration-worker";
    public const string AdminLoginId = "integration-admin";
    public const string UnknownLoginId = "not-provisioned-user";

    private static readonly object Gate = new();
    private static ECDsa? _privateKey;
    private static ECDsaSecurityKey? _publicKey;
    private static string? _kid;

    public static ECDsaSecurityKey PublicKey
    {
        get
        {
            EnsureKey();
            return _publicKey!;
        }
    }

    public static string Kid
    {
        get
        {
            EnsureKey();
            return _kid!;
        }
    }

    public static string ForWorker(int userId = 1) => ForWorkerLogin(WorkerLoginId);

    public static string ForWorker(string loginId) => ForWorkerLogin(loginId);

    public static string ForAdmin(int userId = 1) => ForWorkerLogin(AdminLoginId);

    private static string ForWorkerLogin(string loginId)
    {
        EnsureKey();
        return IapTestJwtFactory.CreateToken(
            _privateKey!,
            _kid!,
            new
            {
                sub = loginId,
                email = $"{loginId}@example.com",
                email_verified = true,
                name = loginId,
                firebase = new { sign_in_provider = "password" }
            },
            topLevelEmail: $"{loginId}@example.com",
            topLevelSub: loginId);
    }

    private static void EnsureKey()
    {
        if (_privateKey is not null)
        {
            return;
        }

        lock (Gate)
        {
            if (_privateKey is not null)
            {
                return;
            }

            (_privateKey, _publicKey, _kid) = IapTestJwtFactory.CreateEs256Key();
        }
    }
}
