using MeasurementSystemAPI.Security.Iap;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace MeasurementSystemAPI.Tests;

public sealed class AppUserAuthenticatorTests : IDisposable
{
    private readonly ECDsa _privateKey;
    private readonly ECDsaSecurityKey _publicKey;
    private readonly string _kid;
    private readonly IapJwtValidator _validator;

    public AppUserAuthenticatorTests()
    {
        (_privateKey, _publicKey, _kid) = IapTestJwtFactory.CreateEs256Key();
        _validator = new IapJwtValidator(
            new IapJwtOptions { Audience = IapTestJwtFactory.Audience },
            new[] { _publicKey });
    }

    public static IEnumerable<object[]> AuthenticateCases =>
        AppUserAuthenticatorCases.AuthenticateCases.Select(testCase => new object[] { testCase });

    /**
     * テストケースを使用し、異なる Identity 入力を紐付ける
     */
    [Theory]
    [MemberData(nameof(AuthenticateCases))]
    public async Task Authenticate_uses_shared_cases(AppUserAuthenticatorCase testCase)
    {
        var jwt = IapTestJwtFactory.CreateToken(
            _privateKey,
            _kid,
            gcip: new
            {
                email = testCase.Email,
                email_verified = true,
                sub = testCase.Subject,
                firebase = new { sign_in_provider = testCase.SignInProvider },
            });

        AppUserLink? link = testCase.DirectoryHasUser
            ? new AppUserLink
            {
                UserId = 10,
                LoginId = testCase.Email,
                DisplayName = "テストユーザー",
                Role = "worker",
            }
            : null;

        var auth = new AppUserAuthenticator(_validator, new FakeDirectory(link));

        // IAP JWT からアプリユーザーを解決
        var result = await auth.AuthenticateAsync(jwt);

        // レスポンスを取得し、紐付け結果を検証
        Assert.Equal(testCase.ExpectedSucceeded, result.Succeeded);
        if (testCase.ExpectedError is not null)
        {
            // 異常系テストを検証
            Assert.Equal(testCase.ExpectedError, result.Error);
        }
        else
        {
            // 正常系テストを検証
            Assert.NotNull(result.User);
            Assert.Equal(testCase.Email, result.User!.LoginId);
        }
    }

    public void Dispose() => _privateKey.Dispose();

    private sealed class FakeDirectory : IAppUserDirectory
    {
        private readonly AppUserLink? _link;

        public FakeDirectory(AppUserLink? link) => _link = link;

        public Task<AppUserLink?> FindByIdentityAsync(
            IapExternalIdentity identity,
            CancellationToken cancellationToken = default)
            => Task.FromResult(_link);
    }
}
