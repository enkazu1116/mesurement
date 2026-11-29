using MeasurementApp.Service;

namespace MeasurementApp.Server.Tests;

/**
 * IAP + Identity Platform + Firebase Hosting ログイン構成の契約
 */
public sealed class AuthMigrationContractTests
{
    /**
     * 保護側ログインはパスワードを収集しない（公開ログインは authui）
     */
    [Fact]
    public void Login_page_does_not_collect_passwords()
    {
        var path = FindBlazorFile("Components", "Pages", "Login.razor");
        var source = File.ReadAllText(path);

        Assert.DoesNotContain("loginModel.Password", source, StringComparison.Ordinal);
        Assert.DoesNotContain("@bind-Value=\"loginModel.Password\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Type=\"password\"", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("NavigateTo(\"Navigator\"", source, StringComparison.Ordinal);
        Assert.Contains("Firebase Hosting", source, StringComparison.Ordinal);
    }

    /**
     * 公開ログイン UI（authui）は Google / Email-Password（SAML なし）
     */
    [Fact]
    public void Authui_hosts_google_and_email_password()
    {
        var index = FindRepoFile("authui", "public", "index.html");
        var source = File.ReadAllText(index);

        Assert.Contains("Google", source, StringComparison.Ordinal);
        Assert.Contains("Email", source, StringComparison.Ordinal);
        Assert.Contains("Password", source, StringComparison.Ordinal);
        Assert.DoesNotContain("SAML", source, StringComparison.Ordinal);
        Assert.Contains("firebaseui-auth-container", source, StringComparison.Ordinal);
    }

    /**
     * LoginService はパスワード認証 API を呼ばない
     */
    [Fact]
    public void LoginService_does_not_post_password_to_users_authenticate()
    {
        var path = FindBlazorFile("Service", "LoginService.cs");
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

    private static string FindBlazorFile(params string[] parts)
    {
        return FindRepoFile(new[] { "MeasurementApp_BlazorServer", "MeasurementApp.Server" }.Concat(parts).ToArray());
    }

    private static string FindRepoFile(params string[] parts)
    {
        var relative = Path.GetFullPath(Path.Combine(parts));
        if (File.Exists(relative))
        {
            return relative;
        }

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(new[] { dir.FullName }.Concat(parts).ToArray());
            if (File.Exists(candidate))
            {
                return candidate;
            }

            // テスト出力ディレクトリから MeasurementApp.Server 直下も探す
            candidate = Path.Combine(new[] { dir.FullName, "MeasurementApp.Server" }.Concat(parts).ToArray());
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join('/', parts));
    }
}
