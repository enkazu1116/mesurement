using System.Net;
using MeasurementApp.Service;

namespace MeasurementApp.Server.Tests;

public sealed class LoginServiceTests
{
    public static IEnumerable<object[]> SessionCases =>
        LoginServiceCases.SessionCases.Select(c => new object[] { c });

    /**
     * テストケースを使用し、BFF 経由の IAP セッション確認を検証する
     */
    [Theory]
    [MemberData(nameof(SessionCases))]
    public async Task Login_uses_shared_cases(LoginServiceCase testCase)
    {
        var handler = testCase.HasIapAssertion
            ? RecordingHttpMessageHandler.Json(
                HttpStatusCode.OK,
                """{"userName":"IAP User","userRole":"ROLE_WORKER","token":"iap-session"}""")
            : RecordingHttpMessageHandler.Json(HttpStatusCode.Unauthorized, "{}");

        using var http = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost/")
        };
        var service = new LoginService(http);

        var result = await service.Login();

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.EndsWith("/bff/auth/session", request.RequestUri!.AbsoluteUri);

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
            var candidate = Path.Combine(dir.FullName, "MeasurementApp.Client", "Service", fileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        var relative = Path.GetFullPath(Path.Combine(
            "MeasurementApp_BlazorServer",
            "MeasurementApp.Client",
            "Service",
            fileName));
        if (File.Exists(relative))
        {
            return relative;
        }

        throw new FileNotFoundException(fileName);
    }
}
