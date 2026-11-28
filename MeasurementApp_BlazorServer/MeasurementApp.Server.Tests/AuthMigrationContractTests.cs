using MeasurementApp.Service;

namespace MeasurementApp.Server.Tests;

/**
 * IAP + Identity Platform 移行後に Blazor が満たすべき契約
 */
public sealed class AuthMigrationContractTests
{
    /**
     * ログイン画面はパスワードを収集しない
     */
    [Fact]
    public void Login_page_does_not_collect_passwords()
    {
        var path = FindFile("Components", "Pages", "Login.razor");
        var source = File.ReadAllText(path);

        Assert.DoesNotContain("loginModel.Password", source, StringComparison.Ordinal);
        Assert.DoesNotContain("@bind-Value=\"loginModel.Password\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Type=\"password\"", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Identity Platform", source, StringComparison.Ordinal);
    }

    /**
     * LoginService はパスワード認証 API を呼ばない
     */
    [Fact]
    public void LoginService_does_not_post_password_to_users_authenticate()
    {
        var path = FindFile("Service", "LoginService.cs");
        var source = File.ReadAllText(path);

        Assert.DoesNotContain("Users/authenticate", source, StringComparison.Ordinal);
        Assert.Contains("IapAssertionStore", source, StringComparison.Ordinal);
    }

    /**
     * LoginService は IAP セッション確認に切り替わっている
     */
    [Fact]
    public void LoginService_uses_iap_assertion_store()
    {
        var ctor = typeof(LoginService).GetConstructors().Single();
        Assert.Contains(ctor.GetParameters(), p => p.ParameterType == typeof(IapAssertionStore));
    }

    private static string FindFile(params string[] parts)
    {
        var relative = Path.GetFullPath(Path.Combine(
            new[] { "MeasurementApp_BlazorServer", "MeasurementApp.Server" }.Concat(parts).ToArray()));
        if (File.Exists(relative))
        {
            return relative;
        }

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(new[] { dir.FullName, "MeasurementApp.Server" }.Concat(parts).ToArray());
            if (File.Exists(candidate))
            {
                return candidate;
            }

            candidate = Path.Combine(new[] { dir.FullName }.Concat(parts).ToArray());
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join('/', parts));
    }
}
