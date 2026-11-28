using MeasurementApp.Service;

namespace MeasurementApp.Server.Tests;

public sealed class LoginServiceTests
{
    public static IEnumerable<object[]> SessionCases =>
        LoginServiceCases.SessionCases.Select(c => new object[] { c });

    /**
     * テストケースを使用し、IAP セッション確認を検証する
     */
    [Theory]
    [MemberData(nameof(SessionCases))]
    public async Task Login_uses_shared_cases(LoginServiceCase testCase)
    {
        var store = new IapAssertionStore();
        if (testCase.HasIapAssertion)
        {
            store.Set("test-iap-jwt");
        }

        var service = new LoginService(store);

        // LoginService は IAP ストアのみを見る
        var result = await service.Login();

        if (testCase.ExpectedSuccess)
        {
            Assert.NotNull(result);
            Assert.Equal("iap-session", result!.Token);
        }
        else
        {
            Assert.Null(result);
            Assert.Equal(401, service.ErrCode);
        }
    }

    /**
     * LoginService は Users/authenticate へパスワードを送らない
     */
    [Fact]
    public void LoginService_source_does_not_post_password()
    {
        var path = FindSource("LoginService.cs");
        var source = File.ReadAllText(path);

        Assert.DoesNotContain("Users/authenticate", source, StringComparison.Ordinal);
        Assert.DoesNotContain("password", source, StringComparison.OrdinalIgnoreCase);
    }

    private static string FindSource(string fileName)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "MeasurementApp.Server", "Service", fileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            candidate = Path.Combine(dir.FullName, "Service", fileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        // リポジトリ相対（テスト実行 cwd）
        var relative = Path.GetFullPath(Path.Combine(
            "MeasurementApp_BlazorServer",
            "MeasurementApp.Server",
            "Service",
            fileName));
        if (File.Exists(relative))
        {
            return relative;
        }

        throw new FileNotFoundException(fileName);
    }
}
