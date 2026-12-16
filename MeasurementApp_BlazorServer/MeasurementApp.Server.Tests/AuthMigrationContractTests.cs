using MeasurementApp.Service;

namespace MeasurementApp.Server.Tests;

/**
 * IAP + Identity Platform + Firebase Hosting ログイン構成の契約（WASM + BFF）
 */
public sealed class AuthMigrationContractTests
{
    /**
     * 保護側ログインはパスワードを収集しない（公開ログインは authui）
     */
    [Fact]
    public void Login_page_does_not_collect_passwords()
    {
        var path = FindClientFile("Components", "Pages", "Login.razor");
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
     * LoginService はパスワード認証 API を呼ばず、BFF の IAP セッション確認のみ行う
     */
    [Fact]
    public void LoginService_does_not_post_password_to_users_authenticate()
    {
        var path = FindClientFile("Service", "LoginService.cs");
        var source = File.ReadAllText(path);

        Assert.DoesNotContain("Users/authenticate", source, StringComparison.Ordinal);
        Assert.Contains("bff/auth/session", source, StringComparison.Ordinal);
    }

    /**
     * BFF の認証コントローラは IAP アサーションヘッダのみ検証する
     */
    [Fact]
    public void BffAuthController_validates_iap_assertion_header()
    {
        var path = FindServerFile("Controllers", "BffAuthController.cs");
        var source = File.ReadAllText(path);

        Assert.Contains("IapAssertionStore.HeaderName", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Users/authenticate", source, StringComparison.Ordinal);
    }

    private static string FindClientFile(params string[] parts)
    {
        return FindRepoFile(new[] { "MeasurementApp_BlazorServer", "MeasurementApp.Client" }.Concat(parts).ToArray());
    }

    private static string FindServerFile(params string[] parts)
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

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join('/', parts));
    }
}
